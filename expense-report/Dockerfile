FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files first for layer caching
COPY Expense.Api/Expense.Api.csproj Expense.Api/
COPY Expense.Shared/Expense.Shared.csproj Expense.Shared/
COPY Expense.Shared.Contracts/Expense.Shared.Contracts.csproj Expense.Shared.Contracts/
COPY Expense.Shared.Messaging/Expense.Shared.Messaging.csproj Expense.Shared.Messaging/
COPY Modules/Authorization/Authorization/Authorization.csproj Modules/Authorization/Authorization/
COPY Modules/ExpenseReport/ExpenseReport/ExpenseReport.csproj Modules/ExpenseReport/ExpenseReport/

RUN dotnet restore Expense.Api/Expense.Api.csproj

# Copy everything and publish
COPY . .
RUN dotnet publish Expense.Api/Expense.Api.csproj -c Release -o /app/publish --no-restore

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Expense.Api.dll"]
