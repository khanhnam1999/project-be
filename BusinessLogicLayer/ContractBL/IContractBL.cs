using CommonDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace BusinessLogicLayer
{
    public interface IContractBL : IBaseBL<Contract>
    {
        Guid AddOrRestoreResidentToContract(ContractResident contractResident);

        Guid UpdateResidentToContract(ContractResident contractResident);
    }
}
