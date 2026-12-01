# Keycloak realm

`app-realm.json` is imported when Keycloak starts. It holds one realm, `app`, with one confidential client per app.

- Each client's URL and secret come from environment variables: `BACKOFFICE_URL`, `BACKOFFICE_CLIENT_SECRET`, `STOREFRONT_URL`, `STOREFRONT_CLIENT_SECRET`. The AppHost sets them.
- The file pins the id of each test user. Our demo data links its accounts to these ids, so do not change them.
- Test users: `ada` (Backoffice admin, Storefront customer), `sam` (Storefront admin), `carol` (Storefront customer). The password is the user name.
