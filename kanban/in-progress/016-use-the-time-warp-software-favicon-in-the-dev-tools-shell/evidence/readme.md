# Evidence

Captured from `./bin/dev run` (standalone host, http://localhost:5290) with playwright-cli. Playwright runs headless, so it draws no tab strip. The page head and the served icon are therefore captured separately.

- evidence/app.png route / principal anonymous (Development, no auth) look at the App.razor shell (Repo explorer home) whose head carries `<link rel="icon" type="image/png" href="_content/TimeWarp.DevTools.Shell/favicon.lo3h3aciny.png">` (checked with playwright eval)
- evidence/about.png route /about principal anonymous (Development, no auth) look at the shell page that now carries `<link rel="icon" type="image/png" href="_content/TimeWarp.DevTools.Shell/favicon.lo3h3aciny.png">` in its head (checked with playwright eval)
- evidence/favicon-png.png route /_content/TimeWarp.DevTools.Shell/favicon.lo3h3aciny.png principal anonymous (Development, no auth) look at the TimeWarp Software logo served from the link's href (HTTP 200, image/png)
