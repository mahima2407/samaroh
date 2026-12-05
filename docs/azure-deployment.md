# Samaroh — Azure Deployment Guide

This guide walks through deploying **Samaroh** (ASP.NET Core 8 Web API + React SPA + Azure SQL) to Microsoft Azure using free/low-cost tiers.

---

## 1. Prerequisites
- Azure account (Azure for Students / Free Trial / Pay-As-You-Go)
- [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) (`az login`)
- GitHub repository with `main` branch

---

## 2. Step-by-Step Provisioning (`az` CLI)

Set variables (replace `<unique-suffix>` with e.g. your initials/numbers):
```bash
RESOURCE_GROUP="rg-samaroh-prod"
LOCATION="centralindia"
PLAN_NAME="plan-samaroh-linux"
API_APP_NAME="samaroh-api-<unique-suffix>"
SQL_SERVER="sql-samaroh-<unique-suffix>"
SQL_DB="SamarohEventManagementDb"
SQL_ADMIN="samarohadmin"
SQL_PASS="StrongAzureSql@2026!"
SWA_NAME="samaroh-web-<unique-suffix>"
APP_INSIGHTS="appi-samaroh-prod"
```

### Step 1: Resource Group
```bash
az group create --name $RESOURCE_GROUP --location $LOCATION
```
*(Portal: **Resource groups -> Create -> rg-samaroh-prod**)*

### Step 2: Azure SQL Server & Azure SQL Database (Free Offer / Basic)
```bash
az sql server create \
  --name $SQL_SERVER \
  --resource-group $RESOURCE_GROUP \
  --location $LOCATION \
  --admin-user $SQL_ADMIN \
  --admin-password $SQL_PASS

# Allow Azure App Service to reach Azure SQL
az sql server firewall-rule create \
  --resource-group $RESOURCE_GROUP \
  --server $SQL_SERVER \
  --name AllowAzureServices \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0

# Create database (Free offer if eligible, or Basic 5 DTU)
az sql db create \
  --resource-group $RESOURCE_GROUP \
  --server $SQL_SERVER \
  --name $SQL_DB \
  --edition Basic \
  --capacity 5
```
*(Portal: **SQL databases -> Create**, choose **Free offer** or **Basic**, and under **Networking** enable "Allow Azure services and resources to access this server".)*

### Step 3: App Service Plan (Free `F1` or Basic `B1`) & Web App (.NET 8)
```bash
az appservice plan create \
  --name $PLAN_NAME \
  --resource-group $RESOURCE_GROUP \
  --sku F1 \
  --is-linux

az webapp create \
  --resource-group $RESOURCE_GROUP \
  --plan $PLAN_NAME \
  --name $API_APP_NAME \
  --runtime "DOTNETCORE:8.0"
```
> **Note on Staging Slots**: Deployment slots (`staging`) are only supported on **Standard (`S1`)** or higher App Service plans. On Free (`F1`) or Basic (`B1`), deploy directly to production; if you upgrade to `S1`, create a slot via:
> `az webapp deployment slot create --name $API_APP_NAME --resource-group $RESOURCE_GROUP --slot staging`

### Step 4: Application Insights
```bash
az monitor app-insights component create \
  --app $APP_INSIGHTS \
  --location $LOCATION \
  --resource-group $RESOURCE_GROUP \
  --application-type web
```
Copy the returned `connectionString`.

### Step 5: Azure Static Web Apps (React SPA)
```bash
az staticwebapp create \
  --name $SWA_NAME \
  --resource-group $RESOURCE_GROUP \
  --location eastasia
```
Note the generated Static Web App URL (e.g. `https://<swa-host>.azurestaticapps.net`).

---

## 3. Production App Settings & Health Check

Configure secrets via **Azure App Service -> Settings -> Environment variables** (never commit them in `appsettings.json`):

```bash
SQL_CONN="Server=tcp:${SQL_SERVER}.database.windows.net,1433;Initial Catalog=${SQL_DB};Persist Security Info=False;User ID=${SQL_ADMIN};Password=${SQL_PASS};MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

az webapp config connection-string set \
  --resource-group $RESOURCE_GROUP \
  --name $API_APP_NAME \
  --connection-string-type SQLAzure \
  --settings DefaultConnection="$SQL_CONN"

az webapp config appsettings set \
  --resource-group $RESOURCE_GROUP \
  --name $API_APP_NAME \
  --settings \
    ASPNETCORE_ENVIRONMENT="Production" \
    JwtSettings__SecretKey="REPLACE_WITH_64_CHAR_RANDOM_PRODUCTION_SECRET_KEY" \
    JwtSettings__Issuer="Samaroh.EventManagement.API" \
    JwtSettings__Audience="Samaroh.EventManagement.Client" \
    Cors__AllowedOrigins__0="https://<swa-host>.azurestaticapps.net" \
    APPLICATIONINSIGHTS_CONNECTION_STRING="<your-app-insights-connection-string>"
```

### Health Check Path
In **Azure Portal -> Web App -> Monitoring -> Health check**:
- Enable Health check
- Path: `/health`

---

## 4. Database Migration Strategy
`Program.cs` calls `await DbInitializer.SeedAsync(app.Services);` on startup:
- For SQL Server / Azure SQL (`context.Database.IsRelational()`), `DbInitializer` automatically runs `await context.Database.MigrateAsync()` and seeds roles, default users, 6 categories, and sample events idempotently.
- **Alternative (Pre-deploy SQL script)**:
  ```bash
  dotnet ef migrations script --idempotent --project src/EventManagement.Infrastructure --startup-project src/EventManagement.API -o migrate.sql
  ```

---

## 5. GitHub Secrets & Variables (for `.github/workflows/deploy.yml`)

In **GitHub Repo -> Settings -> Secrets and variables -> Actions**:

| Kind | Name | How to Obtain |
| :--- | :--- | :--- |
| **Secret** | `AZURE_WEBAPP_PUBLISH_PROFILE` | Azure Portal -> Web App -> **Download publish profile** (paste entire XML) |
| **Secret** | `AZURE_STATIC_WEB_APPS_API_TOKEN` | `az staticwebapp secrets list --name $SWA_NAME --query "properties.apiKey" -o tsv` |
| **Variable** | `AZURE_WEBAPP_NAME` | Your Web App name (`samaroh-api-<unique-suffix>`) |
| **Variable** | `VITE_API_URL` | `https://<api-app-name>.azurewebsites.net/api` |

---

## 6. Screenshot Checklist (`/docs/screenshots/`)
Capture and save these screenshots before your final submission:
1. `01-azure-resource-group.png` — Azure Resource Group showing Web App, SQL Server/DB, Static Web App, App Insights
2. `02-azure-app-settings.png` — App Service Environment Variables & Connection Strings (values masked)
3. `03-azure-health-check.png` — Browser showing `https://<api>.azurewebsites.net/health` returning `Healthy`
4. `04-github-actions-ci.png` — Green CI & CD workflow runs in GitHub Actions
5. `05-swagger-jwt.png` — Swagger UI with `Authorize` JWT lock
6. `06-ui-events-white-green.png` — Participant Events page (white & green UI)
7. `07-ui-organiser-hub.png` — Organiser Hub with events & participant modal
8. `08-ui-admin-console.png` — Super Admin attendance report & user role management
