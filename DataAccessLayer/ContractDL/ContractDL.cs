using CommonDataLayer.Entities;
using CommonDataLayer.Enum;
using Microsoft.EntityFrameworkCore;

namespace DataAccessLayer
{
    public class ContractDL : BaseDL<Contract>, IContractDL
    {
        private readonly DbSet<Contract> _dbSet;
        private readonly DbSet<ContractResident> _dbSetCR;
        private readonly DbSet<Apartment> _dbSetApartment;
        private readonly CondoContext _condoContext;
        public ContractDL(CondoContext condoContext) : base(condoContext)
        {
            _condoContext = condoContext;
            _dbSet = condoContext.Set<Contract>();
            _dbSetCR = condoContext.Set<ContractResident>();
            _dbSetApartment = condoContext.Set<Apartment>();
        }

        public Guid AddOrRestoreResidentToContract(ContractResident contractResident)
        {
            ContractResident existing = _dbSetCR.FirstOrDefault(x =>
                x.ContractId == contractResident.ContractId
                && x.ResidentId == contractResident.ResidentId);

            if (existing == null)
            {
                _dbSetCR.Add(contractResident);
            }
            else
            {
                existing.ResidentType = contractResident.ResidentType;
                existing.IsDeleted = false;
                existing.ModifiedDate = DateTime.Now;
                _dbSetCR.Update(existing);
            }

            UpdateApartmentStatus(
                contractResident.ContractId,
                ApartmentStatusEnum.Occupied);
            _condoContext.SaveChanges();
            return contractResident.ContractId;
        }

        public Guid UpdateResidentToContract(ContractResident contractResident)
        {
            ContractResident cr = _dbSetCR
                .Where(x => x.ContractId == contractResident.ContractId
                        && x.ResidentId == contractResident.ResidentId
                        && !x.IsDeleted)
                .FirstOrDefault();
            if (cr == null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy cư dân đang hoạt động trong hợp đồng");
            }

            cr.ResidentType = contractResident.ResidentType;
            cr.IsDeleted = contractResident.IsDeleted;
            cr.ModifiedDate = contractResident.ModifiedDate;

            _dbSetCR.Update(cr);

            if (contractResident.IsDeleted)
            {
                Guid apartmentId = _dbSet
                    .Where(x => x.ContractId == contractResident.ContractId)
                    .Select(x => x.ApartmentId)
                    .FirstOrDefault();
                bool stillHasResidents = _dbSetCR.Any(x =>
                    !x.IsDeleted
                    && !(x.ContractId == contractResident.ContractId
                        && x.ResidentId == contractResident.ResidentId)
                    && _dbSet.Any(contract =>
                        !contract.IsDeleted
                        && contract.ContractId == x.ContractId
                        && contract.ApartmentId == apartmentId));

                if (!stillHasResidents)
                {
                    Contract contract = _dbSet.FirstOrDefault(x =>
                        x.ContractId == contractResident.ContractId
                        && !x.IsDeleted);
                    if (contract != null)
                    {
                        contract.IsDeleted = true;
                        contract.ModifiedDate = DateTime.Now;
                        _dbSet.Update(contract);
                    }

                    UpdateApartmentStatus(
                        contractResident.ContractId,
                        ApartmentStatusEnum.Available);
                }
            }

            _condoContext.SaveChanges();

            return cr.ContractId;
        }

        private void UpdateApartmentStatus(
            Guid contractId,
            ApartmentStatusEnum status)
        {
            Guid apartmentId = _dbSet
                .Where(x => x.ContractId == contractId)
                .Select(x => x.ApartmentId)
                .FirstOrDefault();
            Apartment apartment = _dbSetApartment.FirstOrDefault(x =>
                x.ApartmentId == apartmentId && !x.IsDeleted);

            if (apartment == null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy căn hộ của hợp đồng");
            }

            apartment.Status = status;
            apartment.ModifiedDate = DateTime.Now;
            _dbSetApartment.Update(apartment);
        }

        public override Contract GetById(Guid id)
        {
            var query = _dbSet.Where(NotDeleted<Contract>())
                .Include(x => x.Apartment)
                .Include(x => x.ContractResidents.Where(a => !a.IsDeleted))
                    .ThenInclude(x => x.Resident)
                        .ThenInclude(x => x.Account);
            return query.FirstOrDefault(x => x.ContractId == id);
        }

        public async Task<List<Contract>> GetListContractsWithoutCashType()
        {
            var query = _dbSet.Where(x => !x.IsDeleted && x.Type == ContractTypeEnum.Rental)
                .Include(x => x.Apartment)
                .Include(x => x.ContractResidents.Where(a => !a.IsDeleted))
                    .ThenInclude(x => x.Resident)
                        .ThenInclude(x => x.Account);
            return await query.ToListAsync();
        }
    }
}
