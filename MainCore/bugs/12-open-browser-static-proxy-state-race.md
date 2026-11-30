# 12 - Shared static proxy objects are mutated per call (proxy check can use the wrong proxy)

**Severity:** Medium

## Location
`MainCore\Shared\Commands\OpenBrowserCommand.cs` lines 155-201 (`GetHttpClient`)

## What happens
`_networkCredential`, `_proxyWithAuth` and `_proxyWithoutAuth` (and the `HttpClient`s built on them)
are `static readonly`. `GetHttpClient` mutates them for every access being checked:
```csharp
_networkCredential.UserName = access.ProxyUsername;
_networkCredential.Password = access.ProxyPassword;
_proxyWithAuth.Address = new Uri(proxyUrl);
return _proxyWithAuthHttpClient;
```

## Why it is wrong
Several accounts can open their browser at the same time (each account has its own loop). Two
concurrent proxy checks overwrite each other's address/credentials, so a request meant for proxy A
is sent through proxy B (or with B's credentials). A working proxy can be marked as bad (and a bad one
as good), and proxy credentials are sent to a different proxy host.
`HttpClientHandler` also reads the proxy settings per connection, so changing them after the client was
used is not reliable.

## Suggested direction (not applied)
Create a short-lived `HttpClient` per check (with its own `WebProxy`), or cache a client per proxy
key, instead of mutating shared instances.
