# Use the .NET 10 SDK image to build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Copy and restore
COPY . .
RUN dotnet restore

# Publish the app to the 'out' folder
RUN dotnet publish -c Release -o out

# Use the .NET 10 ASP.NET runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/out .

# Render uses port 10000 by default for free web services
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000

# Replace 'XLAPI.dll' with the actual name of your compiled dll if different
ENTRYPOINT ["dotnet", "XLAPI.dll"]