using Kepri.Domain.Entities;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Inverters.GenericModels;

namespace Kepri.Domain.Inverters
{
    public interface IInverterFactory
    {
        IInverter CreateInverter(PVPlant plant);
    }
}