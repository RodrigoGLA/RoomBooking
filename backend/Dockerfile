FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY RoomBooking/RoomBooking.csproj RoomBooking/
COPY RoomBooking.Application/RoomBooking.Application.csproj RoomBooking.Application/
COPY RoomBooking.Domain/RoomBooking.Domain.csproj RoomBooking.Domain/
COPY RoomBooking.Infrastructure/RoomBooking.Infrastructure.csproj RoomBooking.Infrastructure/
RUN dotnet restore RoomBooking/RoomBooking.csproj

COPY . .
RUN dotnet publish RoomBooking/RoomBooking.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "RoomBooking.dll"]
