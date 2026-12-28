# Messages of Shop.Api

Written by the build. Behaviors are listed in the order in which they run.

## Commands

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `AddToCart` | `Result<Unit>` | `AddToCartHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RemoveFromCart` | `Result<Unit>` | `RemoveFromCartHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RetryMessage` | `Result<Unit>` | `RetryMessageHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `CancelOrder` | `Result<Unit>` | `CancelOrderHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `CancelUnpaidOrders` | `Result<int>` | `CancelUnpaidOrdersHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `PlaceOrder` | `Result<Guid>` | `PlaceOrderHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `ChangePrice` | `Result<Unit>` | `ChangePriceHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `CreateProduct` | `Result<Guid>` | `CreateProductHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RequestSalesReport` | `Result<Unit>` | `RequestSalesReportHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `ResendMail` | `Result<Unit>` | `ResendMailHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |

## Queries

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `GetCart` | `Result<CartDto>` | `GetCartHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetUndeliveredMessages` | `Result<IReadOnlyList<UndeliveredMessage>>` | `GetUndeliveredMessagesHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetMyOrders` | `Result<IReadOnlyList<OrderDto>>` | `GetMyOrdersHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetOrder` | `Result<OrderDto>` | `GetOrderHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `TrackOrder` | `Result<string>` | `TrackOrderHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetMyPrices` | `Result<IReadOnlyDictionary<string, decimal>>` | `GetMyPricesHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetProduct` | `Result<ProductDto>` | `GetProductHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetProducts` | `Result<ProductPage>` | `GetProductsHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetSalesReport` | `Result<SalesReportDto>` | `GetSalesReportHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |
| `GetSentMails` | `Result<IReadOnlyList<MailDto>>` | `GetSentMailsHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |

## Requests

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `CalculateShipping` | `ShippingCost` | `CalculateShippingHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>ResilienceBehavior |  |

## Stream queries

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `ExportOrders` | `ExportedOrder` | `ExportOrdersHandler` | StreamAuthorizationBehavior<br>StreamTimeLimitBehavior |  |

## Notifications

| Message | Handlers | Strategy | Behaviors | Publishes |
|---|---|---|---|---|
| `ShopStarted` | `GreetTeam`<br>`OpenDatabaseConnection` | SequentialContinueOnError | NotificationLogBehavior |  |
| `ProductViewed` | `CountProductView` | Background | NotificationLogBehavior |  |
| `SalesReportDue` | `WriteSalesReport` | Sequential | NotificationLogBehavior | `SalesReportReady` |
| `SalesReportReady` | `ArchiveSalesReport`<br>`PostSalesReport` | Parallel | NotificationLogBehavior |  |
| `OrderCancelledMessage` | `ForgetCachedOrders`<br>`MailAboutOrders` | Sequential | NotificationLogBehavior |  |
| `OrderPaidMessage` | `ForgetCachedOrders`<br>`MailAboutOrders` | Sequential | NotificationLogBehavior |  |
| `OrderCancelled` | `PutPiecesBack`<br>`TellOthersAboutCancellation` | Sequential | NotificationLogBehavior |  |
| `OrderPaid` | `TellOthersAboutPayment` | Sequential | NotificationLogBehavior |  |
| `OrderPlaced` | `EmptyCart` | Sequential | NotificationLogBehavior |  |
| `PaymentDue` | `ChargeOrder` | Sequential | NotificationLogBehavior |  |
| `MailDueAgain` | `SendMailAgain` | Sequential | NotificationLogBehavior |  |
