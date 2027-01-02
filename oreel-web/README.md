# OreelWeb

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 21.2.12.

## Development server

To start a local development server, run:

```bash
ng serve
```

Once the server is running, open your browser and navigate to `http://localhost:4200/`. The application will automatically reload whenever you modify any of the source files.

## Code scaffolding

Angular CLI includes powerful code scaffolding tools. To generate a new component, run:

```bash
ng generate component component-name
```

For a complete list of available schematics (such as `components`, `directives`, or `pipes`), run:

```bash
ng generate --help
```

## Building

To build the project run:

```bash
ng build
```

This will compile your project and store the build artifacts in the `dist/` directory. By default, the production build optimizes your application for performance and speed.

## Running unit tests

To execute unit tests with the [Vitest](https://vitest.dev/) test runner, use the following command:

```bash
ng test
```

## Running end-to-end tests

For end-to-end (e2e) testing, run:

```bash
ng e2e
```

Angular CLI does not come with an end-to-end testing framework by default. You can choose one that suits your needs.

## Deploying to Vercel

The app deploys as static files plus one Node function. `vercel.json` serves `dist/oreel-web/browser`
from the CDN and sends every other request to `api/index.mjs`, which runs the Express app from
`src/server.ts`: server-side rendering, plus the `/api` proxy to oreel-api. Because the browser only
talks to the Vercel domain, oreel-api's HttpOnly, SameSite=Strict session cookies stay first-party.

1. Deploy oreel-api first (for example to Render) and note its public URL.
2. Import the repository in Vercel and set **Root Directory** to `oreel-web`. Leave the framework
   preset as "Other"; `vercel.json` supplies the build settings.
3. Add these environment variables (Production and Preview):

   | Variable | Value |
   | --- | --- |
   | `OREEL_API_URL` | **Required.** oreel-api's origin, e.g. `https://oreel-app.onrender.com`. The server refuses to start on Vercel without it, and rejects values with a path such as `…/api` |
   | `NG_ALLOWED_HOSTS` | Only for a custom domain, e.g. `oreel.com,www.oreel.com`. `*.vercel.app` and `localhost` are already allowed in `angular.json` |

4. On oreel-api, point payment redirects at the Vercel domain, e.g.
   `Payments__Sandbox__CheckoutBaseUrl=https://<your-app>.vercel.app/checkout/sandbox`.

`.env.example` lists these variables. The app calls oreel-api's versioned endpoints (`/api/v1/...`);
`src/app/core/api/api-paths.ts` holds the version, so moving to a new API version is a one-line change.

Check the function against a production build before deploying:

```bash
npm run build
npm run test:vercel
```

## Additional Resources

For more information on using the Angular CLI, including detailed command references, visit the [Angular CLI Overview and Command Reference](https://angular.dev/tools/cli) page.
