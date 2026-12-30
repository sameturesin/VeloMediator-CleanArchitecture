# VeloMediator Clean Architecture sample

[![CI](https://github.com/sameturesin/VeloMediator-CleanArchitecture/actions/workflows/ci.yml/badge.svg)](https://github.com/sameturesin/VeloMediator-CleanArchitecture/actions/workflows/ci.yml)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue)](LICENSE)

A small shop with products, a cart, orders, payments and mails. It shows [VeloMediator](https://github.com/sameturesin/VeloMediator) in a .NET 10 web API with Clean Architecture, EF Core, and PostgreSQL or SQL Server. All nine packages are in use, and they come from [nuget.org](https://www.nuget.org/packages/VeloMediator), as they would in your application.

- [Run it](#run-it)
- [What happens when you order](#what-happens-when-you-order)
- [Projects](#projects)
- [Where to find each feature](#where-to-find-each-feature)
- [Add a feature with the templates](#add-a-feature-with-the-templates)
- [Coming from MediatR](#coming-from-mediatr)
- [A native tool](#a-native-tool)
- [Tests](#tests)
- [Decisions worth knowing](#decisions-worth-knowing)
- [Before you use this in production](#before-you-use-this-in-production)

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker.

```shell
docker compose up -d
dotnet run --project src/Shop.Api
```

With SQL Server instead of PostgreSQL:

```shell
docker compose --profile sqlserver up -d
dotnet run --project src/Shop.Api --launch-profile SqlServer
```

| Address | What you see |
|---|---|
| http://localhost:5080/docs | All endpoints, to try in the browser |
| http://localhost:18888 | Traces, metrics and logs |
| http://localhost:5080/health | Healthy, or Degraded when a message could not be delivered |

There is no password. The header `X-Demo-User` says who you are: `ada` (customer), `grace` (wholesale customer) or `admin`. [Shop.http](src/Shop.Api/Shop.http) contains requests to send one after the other.

The payment token of an order decides what the simulated payment provider does:

| Token | Result |
|---|---|
| `tok_ok` | Paid |
| `tok_declined` | Declined: the order is cancelled and the pieces go back into the stock |
| `tok_unstable` | The provider does not answer the first time. The outbox tries again |
| `tok_down` | It never answers. After three attempts the message waits at `/undelivered-messages` |

On the very first start, EF Core logs a few failed commands. It looks for the tables of its migrations, which do not exist yet.

## What happens when you order

```mermaid
sequenceDiagram
    participant C as Client
    participant A as PlaceOrder
    participant D as Database
    participant W as Outbox worker
    participant M as Mailing module
    C->>A: POST /orders with an Idempotency-Key
    Note over A: validate, check the permission, begin a transaction
    A->>A: take pieces from the stock, create the order
    A->>A: OrderPlaced (domain event) empties the cart
    A->>D: one commit: order, history, stock, cart, PaymentDue, reminder for later, stored answer
    A->>C: 201 Created
    W->>D: read PaymentDue
    W->>W: charge the payment, mark the order as paid
    W->>D: one commit: paid order, OrderPaidMessage, inbox entry
    W->>M: OrderPaidMessage
    M->>D: one commit: mail, inbox entry
```

If the process stops at any point, nothing is lost: what was not committed never happened, and what waits in the outbox is delivered after the next start.

## Projects

```mermaid
flowchart TD
    Api[Shop.Api] --> Infrastructure[Shop.Infrastructure]
    Api --> Application[Shop.Application]
    Api --> Mailing[Shop.Mailing]
    Api --> Database["Shop.Database.PostgreSql<br>Shop.Database.SqlServer"]
    Database --> Infrastructure
    Database --> Mailing
    Infrastructure --> Application
    Application --> Domain[Shop.Domain]
    Application --> Contracts[Shop.Contracts]
    Mailing --> Contracts
    Application --> Kernel[Shop.SharedKernel]
    Mailing --> Kernel
```

| Project | Contains | Knows of VeloMediator |
|---|---|---|
| [Shop.Domain](src/Shop.Domain) | Entities, their rules and events | the interfaces |
| [Shop.Application](src/Shop.Application) | Messages, handlers, validators, ports | `VeloMediator`, `.Behaviors` |
| [Shop.Infrastructure](src/Shop.Infrastructure) | EF Core, simulated partners | `.Behaviors`, `.EntityFrameworkCore` |
| [Shop.Database.PostgreSql](src/Shop.Database.PostgreSql), [Shop.Database.SqlServer](src/Shop.Database.SqlServer) | The connection and the migrations. You need only one of them | nothing |
| [Shop.Mailing](src/Shop.Mailing) | A second module with a database context of its own. Its messages are internal | `VeloMediator`, `.AspNetCore`, `.EntityFrameworkCore` |
| [Shop.Contracts](src/Shop.Contracts) | Messages from the shop to other modules | the interfaces |
| [Shop.SharedKernel](src/Shop.SharedKernel) | `Result<T>`, permission names, one shared behavior | the interfaces |
| [Shop.Api](src/Shop.Api) | Endpoints, and the pipeline in [Program.cs](src/Shop.Api/Program.cs) | all of it |
| [Shop.CatalogCheck](tools/Shop.CatalogCheck) | A command line tool with native AOT | `VeloMediator` |

The build writes [message-map.md](src/Shop.Api/message-map.md): every message with its handler and its behaviors, in the order in which they run.

## Where to find each feature

### Messages

| Feature | Example |
|---|---|
| Command and query | [`CreateProduct`](src/Shop.Application/Products/ProductCommands.cs), [`GetProduct`](src/Shop.Application/Products/ProductQueries.cs) |
| Request that is neither, as a struct, with a singleton handler | [`CalculateShipping`](src/Shop.Application/Products/CalculateShipping.cs) |
| Stream | [`ExportOrders`](src/Shop.Application/Orders/OrderQueries.cs) |
| One handler class for many types | [`WriteOrderHistory`](src/Shop.Application/Orders/OrderHistory.cs) |
| `Send(object)` | [`A_message_can_be_sent_as_an_object`](tests/Shop.IntegrationTests/ShopTests.cs) |
| Failures without exceptions, with details | [`Result<T>`](src/Shop.SharedKernel/Result.cs), [`PlaceOrder`](src/Shop.Application/Orders/PlaceOrder.cs) |
| Scoped, singleton and transient handlers | most handlers, [`CalculateShippingHandler`](src/Shop.Application/Products/CalculateShipping.cs), [`FingerprintHandler`](tools/Shop.CatalogCheck/Messages.cs) |
| Several modules, internal messages | [`MailingModule`](src/Shop.Mailing/MailingModule.cs) |

### Notifications

| Strategy | Example |
|---|---|
| Sequential (default) | [`OrderPlaced`](src/Shop.Application/Orders/PlaceOrder.cs) |
| Sequential, continue on error | [`ShopStarted`](src/Shop.Application/Operations/ShopStarted.cs) |
| Parallel | [`SalesReportReady`](src/Shop.Application/Reports/SalesReports.cs) |
| Background | [`ProductViewed`](src/Shop.Application/Products/ProductViewed.cs) |

### Behaviors

| Feature | Example |
|---|---|
| Order of the pipeline | [Program.cs](src/Shop.Api/Program.cs) |
| Validation with FluentValidation | [`PlaceOrderValidator`](src/Shop.Application/Orders/PlaceOrder.cs) |
| User and permissions from the claims, also for streams | [DemoSignIn.cs](src/Shop.Api/Setup/DemoSignIn.cs) |
| Feature switches | [`ResendMail`](src/Shop.Mailing/MailRequests.cs), [`FeaturesFromConfiguration`](src/Shop.Api/Setup/Operations.cs) |
| Cache for everyone, for a group, for a user | [`GetProducts`, `GetMyPrices`](src/Shop.Application/Products/ProductQueries.cs), [`GetMyOrders`](src/Shop.Application/Orders/OrderQueries.cs) |
| Shorter time in the memory of each server | [`GetProducts`](src/Shop.Application/Products/ProductQueries.cs) |
| Cache made invalid by a command, or by a notification handler | [`ChangePrice`](src/Shop.Application/Products/ProductCommands.cs), [`ForgetCachedOrders`](src/Shop.Application/Orders/ForgetCachedOrders.cs) |
| Retries of a command after a conflict | [`PlaceOrder`](src/Shop.Application/Orders/PlaceOrder.cs), [`ChangePrice`](src/Shop.Application/Products/ProductCommands.cs) |
| Limit for slow requests, general time limit, which errors are repeated | [ShopInfrastructure.cs](src/Shop.Infrastructure/ShopInfrastructure.cs) |
| Retries, time limit and circuit breaker | [`TrackOrder`](src/Shop.Application/Orders/OrderQueries.cs) with the pipeline in [ShopInfrastructure.cs](src/Shop.Infrastructure/ShopInfrastructure.cs) |
| Audit table | [ShopInfrastructure.cs](src/Shop.Infrastructure/ShopInfrastructure.cs), [`ShopDbContext`](src/Shop.Infrastructure/Persistence/ShopDbContext.cs) |
| Own behavior for all requests, as a singleton | [`KnownErrorsBehavior`](src/Shop.Infrastructure/KnownErrorsBehavior.cs) |
| Own behavior for some requests | [`ThrottleBehavior`](src/Shop.SharedKernel/ThrottleBehavior.cs) |
| Own behavior for notifications | [Behaviors.cs](src/Shop.Api/Setup/Behaviors.cs) |
| Log, permissions and time limit for streams | [Program.cs](src/Shop.Api/Program.cs) |

### EF Core

| Feature | Example |
|---|---|
| One transaction for each command | every command; `SaveChanges` is not called in their handlers |
| Domain events inside the transaction | [`Order`](src/Shop.Domain/Order.cs), [`PutPiecesBack`](src/Shop.Application/Orders/CancelOrder.cs) |
| Outbox, from an entity or directly | [`PaymentDue`](src/Shop.Domain/Order.cs), [`RequestSalesReport`](src/Shop.Application/Reports/SalesReports.cs) |
| Outbox message for later | [`PlanPaymentReminder`](src/Shop.Application/Orders/RemindAboutPayment.cs) |
| Outbox messages in order | [`OrderPaidMessage`](src/Shop.Contracts/OrderMessages.cs) |
| A changed message that stored ones cannot follow is a warning | [stored-messages.txt](src/Shop.Application/stored-messages.txt) |
| Recurring command, on one server at a time | [ScheduledJobs.cs](src/Shop.Api/Setup/ScheduledJobs.cs) |
| Inbox: the work in the database happens once | [`MailAboutOrders`](src/Shop.Mailing/OrderMails.cs) |
| Idempotent command | [`PlaceOrder`](src/Shop.Application/Orders/PlaceOrder.cs) |
| Two contexts in one application | [ShopInfrastructure.cs](src/Shop.Infrastructure/ShopInfrastructure.cs), [MailingModule.cs](src/Shop.Mailing/MailingModule.cs) |
| PostgreSQL and SQL Server | [Shop.Database.PostgreSql](src/Shop.Database.PostgreSql), [Shop.Database.SqlServer](src/Shop.Database.SqlServer) |
| Settings of the outbox worker | [appsettings.json](src/Shop.Api/appsettings.json) |
| Connection lost during the commit | [`KnownErrorsBehavior`](src/Shop.Infrastructure/KnownErrorsBehavior.cs) |
| Undelivered messages: list, retry one or all, health check | [UndeliveredMessages.cs](src/Shop.Application/Operations/UndeliveredMessages.cs), [`OutboxHealthCheck`](src/Shop.Api/Setup/Operations.cs) |

### Web, build and tests

| Feature | Example |
|---|---|
| ProblemDetails in minimal APIs and controllers | [Endpoints](src/Shop.Api/Endpoints), [`ProductsController`](src/Shop.Api/Controllers/ProductsController.cs) |
| Another status than the usual one | [CartEndpoints.cs](src/Shop.Api/Endpoints/CartEndpoints.cs) |
| Queries as tools for an AI model | [`GetMyOrders`](src/Shop.Application/Orders/OrderQueries.cs), [Assistant.cs](src/Shop.Api/Setup/Assistant.cs) |
| Traces and metrics with OpenTelemetry | [Operations.cs](src/Shop.Api/Setup/Operations.cs) |
| Interceptors | [Shop.Api.csproj](src/Shop.Api/Shop.Api.csproj) |
| Message map | [Directory.Build.props](Directory.Build.props) |
| A forgotten permission is a build error | [.editorconfig](.editorconfig) |
| Fake mediator, pipelines in unit tests, recorder, messages without HTTP | [tests](tests) |
| Native AOT | [Shop.CatalogCheck](tools/Shop.CatalogCheck) |
| Templates | [Add a feature](#add-a-feature-with-the-templates) |
| Migration tool | [Coming from MediatR](#coming-from-mediatr) |

## Add a feature with the templates

Build the solution once before, so that the templates find the namespace of the project.

```shell
dotnet build
dotnet new install VeloMediator.Templates@1.0.0-preview.4
cd src/Shop.Application
dotnet new velo-command -n WriteReview --response "Result<Guid>" -o Reviews
dotnet new velo-query -n GetReviews --response "Result<string>" -o Reviews
dotnet new velo-notification -n ReviewWritten --strategy Background -o Reviews
```

Each command writes one file with a message and its handler. The build then tells you what is missing here: `using Shop.SharedKernel;` for `Result<T>`, and `[RequirePermission]` on the command, because this repository [demands it](.editorconfig). A new project with handlers starts with `dotnet new velo-module -n ReviewsModule`.

## Coming from MediatR

[migration/before](migration/before) is a small program with MediatR 12.5.0. [migration/after](migration/after) is what the tool made of it, without a change by hand. Both print the same.

```shell
dotnet tool install --global VeloMediator.Migration --prerelease
velomediator-migrate                                  # shows what would change
velomediator-migrate --write --commands-and-queries   # changes the files
```

[build/check-tools.sh](build/check-tools.sh) repeats this in an empty folder, and also builds a project from the templates.

## A native tool

[Shop.CatalogCheck](tools/Shop.CatalogCheck) checks a file with products before somebody imports it. It has a module, a stream and behaviors of its own, and `dotnet publish` makes one native file that needs no .NET installation. This needs the [tools for native AOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites).

```shell
dotnet publish tools/Shop.CatalogCheck -o out
./out/Shop.CatalogCheck my-products.csv
```

The web API is not published this way, because EF Core does not fully support native AOT.

## Tests

```shell
dotnet test --solution Shop.slnx
```

- [Unit tests](tests/Shop.UnitTests) cover the domain, a handler, behaviors and a controller, each alone. They also check that no project knows another one that it should not know.
- [Integration tests](tests/Shop.IntegrationTests) send HTTP requests to the whole application with a real database in Docker. The same tests run on PostgreSQL and on SQL Server. They cover, among others, double clicks, two customers who want the last piece, a payment provider that is down, the reminder half an hour later, and the retry of a message that was given up.

## Decisions worth knowing

- **The application project uses EF Core queries.** It sees `IShopDb` with `DbSet` properties, but neither the database product nor the mapping. Repositories would hide EF Core completely, at the price of a method for each query.
- **The domain references `VeloMediator.Abstractions`.** The package contains interfaces and attributes and has no dependencies. If you want a domain without any package, let the handlers call `IOutbox` and publish the events.
- **Handlers do not call other companies inside a command.** The payment is charged by an outbox handler, after the order is safe.
- **Handlers of the outbox can run again.** The database part happens once. For the payment, the order number tells the provider that it is the same payment. A mail could be sent twice if the process stops at the wrong moment.
- **Domain events stay in the shop.** Other modules get messages from `Shop.Contracts`, whose names never change.

## Before you use this in production

- Replace the [demo sign-in](src/Shop.Api/Setup/DemoSignIn.cs). It believes everybody, and it does not start outside of the Development environment.
- Replace the [simulated partners](src/Shop.Infrastructure/Simulation/Partners.cs) and the [mail server](src/Shop.Mailing/MailServer.cs) that only writes to the log.
- Replace the [simulated model](src/Shop.Api/Setup/Assistant.cs) of the assistant, or leave it out. What a query returns goes to the provider of the model.
- Apply migrations during the deployment, not at the start of the application.
- Put passwords into a secret store. The one in this repository is for the local container.
- VeloMediator is a preview version. Its API may still change.

## License

Copyright (c) 2026 Samet ÜRESİN. Licensed under [Apache-2.0](LICENSE).
