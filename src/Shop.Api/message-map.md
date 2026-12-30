# Messages of Shop.Api

Written by the build. Behaviors are listed in the order in which they run.

## Commands

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `AddToCart` | `Result<Unit>` | `AddToCartHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RemoveFromCart` | `Result<Unit>` | `RemoveFromCartHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RetryAllMessages` | `Result<int>` | `RetryAllMessagesHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RetryMessage` | `Result<Unit>` | `RetryMessageHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `CancelOrder` | `Result<Unit>` | `CancelOrderHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `CancelUnpaidOrders` | `Result<int>` | `CancelUnpaidOrdersHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `PlaceOrder` | `Result<Guid>` | `PlaceOrderHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `ChangePrice` | `Result<Unit>` | `ChangePriceHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `CreateProduct` | `Result<Guid>` | `CreateProductHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `RequestSalesReport` | `Result<Unit>` | `RequestSalesReportHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |
| `ResendMail` | `Result<Unit>` | `ResendMailHandler` | LoggingBehavior<br>AuditBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>ThrottleBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior<br>TransactionBehavior<br>IdempotencyBehavior |  |

## Queries

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `GetCart` | `Result<CartDto>` | `GetCartHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetUndeliveredMessages` | `Result<IReadOnlyList<UndeliveredMessage>>` | `GetUndeliveredMessagesHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetMyOrders` | `Result<IReadOnlyList<OrderDto>>` | `GetMyOrdersHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetOrder` | `Result<OrderDto>` | `GetOrderHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetOrderHistory` | `Result<IReadOnlyList<OrderHistoryLine>>` | `GetOrderHistoryHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `TrackOrder` | `Result<string>` | `TrackOrderHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetMyPrices` | `Result<IReadOnlyDictionary<string, decimal>>` | `GetMyPricesHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetProduct` | `Result<ProductDto>` | `GetProductHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetProducts` | `Result<ProductPage>` | `GetProductsHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetSalesReport` | `Result<SalesReportDto>` | `GetSalesReportHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |
| `GetSentMails` | `Result<IReadOnlyList<MailDto>>` | `GetSentMailsHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |

## Requests

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `CalculateShipping` | `ShippingCost` | `CalculateShippingHandler` | LoggingBehavior<br>ValidationBehavior<br>AuthorizationBehavior<br>FeatureBehavior<br>CachingBehavior<br>KnownErrorsBehavior<br>CircuitBreakerBehavior<br>ResilienceBehavior |  |

## Stream queries

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `ExportOrders` | `ExportedOrder` | `ExportOrdersHandler` | StreamLoggingBehavior<br>StreamAuthorizationBehavior<br>StreamTimeoutBehavior |  |

## Notifications

| Message | Handlers | Strategy | Behaviors | Publishes |
|---|---|---|---|---|
| `ShopStarted` | `GreetTeam`<br>`OpenDatabaseConnection` | SequentialContinueOnError | NotificationLogBehavior |  |
| `PaymentReminderDue` | `RemindAboutPayment` | Sequential | NotificationLogBehavior |  |
| `ProductViewed` | `CountProductView` | Background | NotificationLogBehavior |  |
| `SalesReportDue` | `WriteSalesReport` | Sequential | NotificationLogBehavior | `SalesReportReady` |
| `SalesReportReady` | `ArchiveSalesReport`<br>`PostSalesReport` | Parallel | NotificationLogBehavior |  |
| `OrderCancelledMessage` | `ForgetCachedOrders`<br>`MailAboutOrders` | Sequential | NotificationLogBehavior |  |
| `OrderPaidMessage` | `ForgetCachedOrders`<br>`MailAboutOrders` | Sequential | NotificationLogBehavior |  |
| `OrderUnpaidMessage` | `MailAboutOrders` | Sequential | NotificationLogBehavior |  |
| `OrderCancelled` | `PutPiecesBack`<br>`TellOthersAboutCancellation`<br>`WriteOrderHistory<OrderCancelled>` | Sequential | NotificationLogBehavior |  |
| `OrderPaid` | `TellOthersAboutPayment`<br>`WriteOrderHistory<OrderPaid>` | Sequential | NotificationLogBehavior |  |
| `OrderPlaced` | `EmptyCart`<br>`PlanPaymentReminder`<br>`WriteOrderHistory<OrderPlaced>` | Sequential | NotificationLogBehavior |  |
| `PaymentDue` | `ChargeOrder` | Sequential | NotificationLogBehavior |  |
| `MailDueAgain` | `SendMailAgain` | Sequential | NotificationLogBehavior |  |
