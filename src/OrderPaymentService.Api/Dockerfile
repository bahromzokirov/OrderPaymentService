FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["OrderPaymentService.sln", "."]
COPY ["src/OrderPaymentService.Api/OrderPaymentService.Api.csproj", "src/OrderPaymentService.Api/"]
COPY ["src/Shared/OrderPaymentService.Shared.Kernel/OrderPaymentService.Shared.Kernel.csproj", "src/Shared/OrderPaymentService.Shared.Kernel/"]
COPY ["src/Shared/OrderPaymentService.Shared.Abstractions/OrderPaymentService.Shared.Abstractions.csproj", "src/Shared/OrderPaymentService.Shared.Abstractions/"]
COPY ["src/Shared/OrderPaymentService.Shared.Infrastructure/OrderPaymentService.Shared.Infrastructure.csproj", "src/Shared/OrderPaymentService.Shared.Infrastructure/"]
COPY ["src/Modules/Identity/OrderPaymentService.Identity.Domain/OrderPaymentService.Identity.Domain.csproj", "src/Modules/Identity/OrderPaymentService.Identity.Domain/"]
COPY ["src/Modules/Identity/OrderPaymentService.Identity.Application/OrderPaymentService.Identity.Application.csproj", "src/Modules/Identity/OrderPaymentService.Identity.Application/"]
COPY ["src/Modules/Identity/OrderPaymentService.Identity.Infrastructure/OrderPaymentService.Identity.Infrastructure.csproj", "src/Modules/Identity/OrderPaymentService.Identity.Infrastructure/"]
COPY ["src/Modules/Identity/OrderPaymentService.Identity.Api/OrderPaymentService.Identity.Api.csproj", "src/Modules/Identity/OrderPaymentService.Identity.Api/"]
COPY ["src/Modules/Orders/OrderPaymentService.Orders.Domain/OrderPaymentService.Orders.Domain.csproj", "src/Modules/Orders/OrderPaymentService.Orders.Domain/"]
COPY ["src/Modules/Orders/OrderPaymentService.Orders.Application/OrderPaymentService.Orders.Application.csproj", "src/Modules/Orders/OrderPaymentService.Orders.Application/"]
COPY ["src/Modules/Orders/OrderPaymentService.Orders.Infrastructure/OrderPaymentService.Orders.Infrastructure.csproj", "src/Modules/Orders/OrderPaymentService.Orders.Infrastructure/"]
COPY ["src/Modules/Orders/OrderPaymentService.Orders.Api/OrderPaymentService.Orders.Api.csproj", "src/Modules/Orders/OrderPaymentService.Orders.Api/"]
COPY ["src/Modules/Payments/OrderPaymentService.Payments.Domain/OrderPaymentService.Payments.Domain.csproj", "src/Modules/Payments/OrderPaymentService.Payments.Domain/"]
COPY ["src/Modules/Payments/OrderPaymentService.Payments.Application/OrderPaymentService.Payments.Application.csproj", "src/Modules/Payments/OrderPaymentService.Payments.Application/"]
COPY ["src/Modules/Payments/OrderPaymentService.Payments.Infrastructure/OrderPaymentService.Payments.Infrastructure.csproj", "src/Modules/Payments/OrderPaymentService.Payments.Infrastructure/"]
COPY ["src/Modules/Payments/OrderPaymentService.Payments.Api/OrderPaymentService.Payments.Api.csproj", "src/Modules/Payments/OrderPaymentService.Payments.Api/"]

RUN dotnet restore "src/OrderPaymentService.Api/OrderPaymentService.Api.csproj"

# Copy everything else
COPY . .

WORKDIR "/src/src/OrderPaymentService.Api"
RUN dotnet build "OrderPaymentService.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "OrderPaymentService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "OrderPaymentService.Api.dll"]

