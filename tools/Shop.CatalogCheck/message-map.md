# Messages of Shop.CatalogCheck

Written by the build. Behaviors are listed in the order in which they run.

## Queries

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `Fingerprint` | `string` | `FingerprintHandler` | CountRequests<br>FileErrors |  |

## Requests

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `CheckLine` | `LineProblem` | `CheckLineHandler` | CountRequests |  |

## Stream queries

| Message | Response | Handler | Behaviors | Publishes |
|---|---|---|---|---|
| `ReadLines` | `Line` | `ReadLinesHandler` |  |  |
