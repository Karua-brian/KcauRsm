# KCAU Student Request Service Management System

This is a dependency-free static frontend built inside the repository's existing `frontend/` directory. It uses browser HTML, CSS, and JavaScript and does not introduce a frontend framework.

## Development

1. Start the API using its HTTP profile from the repository root:

   ```sh
   dotnet run --project src/KcauRsm.API --launch-profile http
   ```

   The API profile listens on `http://localhost:5001`. Development demo users and the database connection are configured through the API's existing .NET User Secrets setup.

2. In another terminal, serve the frontend:

   ```sh
   python3 -m http.server 5173 --directory frontend
   ```

3. Open `http://localhost:5173`.

The API permits these two local frontend origins only in Development. The frontend probes the protected administrator and staff endpoints after login to determine which workspace the API authorizes; workspace visibility is not used as an authorization mechanism.

## Deployment

Serve the static files over HTTPS from the chosen frontend host. Set `window.KCAU_CONFIG.apiBaseUrl` in `config.js` to the API origin and configure the API environment with `Frontend__AllowedOrigins__0` (and additional indexed origins as needed). Alternatively, deploy behind a same-origin reverse proxy that routes `/api` to the API. Do not put credentials or tokens in this file.
