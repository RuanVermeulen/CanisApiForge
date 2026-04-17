namespace Canis.Core.Services;

internal static class GenerationConstants
{
    internal static class Templates
    {
        public const string NuGetConfig = "NuGetConfig.sbn";
        public const string PackLocal = "PackLocal.sbn";
        public const string CsprojData = "Csproj.Data.sbn";
        public const string CsprojDomain = "Csproj.Domain.sbn";
        public const string CsprojContracts = "Csproj.Contracts.sbn";
        public const string CsprojRepository = "Csproj.Repository.sbn";
        public const string CsprojServices = "Csproj.Services.sbn";
        public const string CsprojApi = "Csproj.Api.sbn";
        public const string GlobalUsingsData = "GlobalUsings.Data.sbn";
        public const string GlobalUsingsDomain = "GlobalUsings.Domain.sbn";
        public const string GlobalUsingsContracts = "GlobalUsings.Contracts.sbn";
        public const string GlobalUsingsRepository = "GlobalUsings.Repository.sbn";
        public const string GlobalUsingsServices = "GlobalUsings.Services.sbn";
        public const string GlobalUsingsApi = "GlobalUsings.Api.sbn";
        public const string Program = "Program.sbn";
        public const string AppSettings = "AppSettings.sbn";
        public const string DbContext = "DbContext.sbn";
        public const string DbContextBase = "DbContextBase.sbn";
        public const string PaginatedResult = "PaginatedResult.sbn";
        public const string ServiceRegistration = "ServiceRegistration.sbn";
        public const string Entity = "Entity.sbn";
        public const string Dto = "Dto.sbn";
        public const string IEntityRepository = "IEntityRepository.sbn";
        public const string IEntityService = "IEntityService.sbn";
        public const string CreateRequest = "CreateRequest.sbn";
        public const string UpdateRequest = "UpdateRequest.sbn";
        public const string Response = "Response.sbn";
        public const string Repository = "Repository.sbn";
        public const string RepositoryBase = "RepositoryBase.sbn";
        public const string EntityMapper = "EntityMapper.sbn";
        public const string Service = "Service.sbn";
        public const string ServiceBase = "ServiceBase.sbn";
        public const string Controller = "Controller.sbn";
        public const string ControllerBase = "ControllerBase.sbn";
        public const string ContractMapper = "ContractMapper.sbn";
        public const string SearchCriteria = "SearchCriteria.sbn";
        public const string SearchRequest = "SearchRequest.sbn";
        public const string SearchResponse = "SearchResponse.sbn";
    }

    internal static class Layers
    {
        public const string Data = "Data";
        public const string Domain = "Domain";
        public const string Contracts = "Contracts";
        public const string Repository = "Repository";
        public const string Services = "Services";
        public const string Api = "Api";
    }

    internal static class Folders
    {
        public const string Src = "src";
        public const string LocalPackages = "local-packages";
        public const string NugetPackages = "nuget-packages";
        public const string Context = "Context";
        public const string Entities = "Entities";
        public const string Dtos = "DTOs";
        public const string Interfaces = "Interfaces";
        public const string Mappings = "Mappings";
        public const string Requests = "Requests";
        public const string Responses = "Responses";
        public const string Implementations = "Implementations";
        public const string Controllers = "Controllers";
        public const string DependencyInjection = "DependencyInjection";
    }

    internal static class FileNames
    {
        public const string StructureJson = "structure.json";
        public const string NuGetConfig = "NuGet.Config";
        public const string PackLocalScript = "pack-local.ps1";
        public const string GlobalUsings = "GlobalUsings.cs";
        public const string Program = "Program.cs";
        public const string AppSettings = "appsettings.json";
    }
}
