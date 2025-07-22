using Kepri.Domain.DBModels;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Infrastructure.Services.PvPlants;

public interface IPvPlantService
{
    public IEnumerable<PvPlant> GetPvPlantsByInstallerId(Guid installerId);
    public PvPlant GetPvPlant(Guid plantId);
    public Task<PvPlant> CreatePvPlant(CreatePVPlantRequest plant);
    public void UpdatePvPlant(UpdatePVPlantRequest plant);
    public void DeletePvPlant(Guid plantId);
    
}
