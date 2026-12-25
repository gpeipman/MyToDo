# MyToDo frontend

Angular 21 web app. All data is read from and written to the REST API configured in
`public/app-settings.json`. There is no local database, sync engine or service worker.

## Development

```bash
npm install
npm start
```

## Build

```bash
npm run build
```

The static output is written to `dist/mytodo/browser`.

## Tests

```bash
npm test -- --watch=false
```
