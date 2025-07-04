using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Inverters.GenericModels;

namespace Kepri.Infrastructure.Inverters
{
    public interface IInverterFactory
    {
        /// <summary>
        /// Creates the inverter object from the given plant. Pulls the details from the database to create the object.
        /// </summary>
        /// <param name="plant"></param>
        /// <returns></returns>
        IInverter CreateInverter(PvPlant plant);
        /// <summary>
        /// Creates the inverter object from the given plant and the given details.
        /// </summary>
        /// <param name="plant"></param>
        /// <param name="details"></param>
        /// <returns></returns>
        IInverter CreateInverter(PvPlant plant, object details);
        /// <summary>
        /// Creates the inverter object from the given plant id. Pulls all the data required from the database to create the object.
        /// </summary>
        /// <param name="InverterId"></param>
        /// <returns></returns>
        IInverter CreateInverter(Guid InverterId);
    }
}