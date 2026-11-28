# Security Policy

## Supported versions

Only the latest release is supported. If you find a problem, first update to the newest version from the [Releases page](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/releases) and check whether it is still there.

## About this app's security surface

BTC Ticker JPY is deliberately simple: it makes one read-only HTTPS request to the bitFlyer public API every 15 seconds. It has no account, no API key, no sign-in, and it collects no data (see the [privacy policy](https://sites.google.com/view/btcticker-privacy)). It never handles money, orders or exchange credentials.

The Microsoft Store version is signed by Microsoft. GitHub downloads are unsigned — if Windows Smart App Control blocks one, that is expected; prefer the Store version.

## Reporting a vulnerability

If you find a security problem, please **do not** open a public issue. Use GitHub's private vulnerability reporting instead: the repo's **Security** tab → *Report a vulnerability*. You will get a reply as soon as possible, and a fix will be released before the details are made public.
