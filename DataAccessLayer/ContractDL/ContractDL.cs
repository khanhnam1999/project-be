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

        public async Task<Guid> AddOrRestoreResidentToContract(
            ContractResident contractResident)
        {
            ContractResident existing = await _dbSetCR.FirstOrDefaultAsync(x =>
                x.ContractId == contractResident.ContractId
                && x.ResidentId == contractResident.ResidentId);

            if (existing == null)
            {
                _dbSetCR.Add(contractResident);
            }
            else
            {
                // Bản ghi dùng khóa kép nên không thể INSERT lần hai.
                // Nếu cư dân từng rời đi, khôi phục chính bản ghi cũ.
                existing.ResidentType = contractResident.ResidentType;
                existing.IsDeleted = false;
                existing.ModifiedDate = DateTime.Now;
                _dbSetCR.Update(existing);
            }

            await UpdateApartmentStatus(
                contractResident.ContractId,
                ApartmentStatusEnum.Occupied);
            await _condoContext.SaveChangesAsync();
            return contractResident.ContractId;
        }

        public async Task<Guid> UpdateResidentToContract(
            ContractResident contractResident)
        {
            ContractResident cr = await _dbSetCR
                .Where(x => x.ContractId == contractResident.ContractId
                        && x.ResidentId == contractResident.ResidentId
                        && !x.IsDeleted)
                .FirstOrDefaultAsync();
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
                Guid apartmentId = await _dbSet
                    .Where(x => x.ContractId == contractResident.ContractId)
                    .Select(x => x.ApartmentId)
                    .FirstOrDefaultAsync();
                bool stillHasResidents = await _dbSetCR.AnyAsync(x =>
                    !x.IsDeleted
                    && !(x.ContractId == contractResident.ContractId
                        && x.ResidentId == contractResident.ResidentId)
                    && _dbSet.Any(contract =>
                        !contract.IsDeleted
                        && contract.ContractId == x.ContractId
                        && contract.ApartmentId == apartmentId));

                if (!stillHasResidents)
                {
                    // Cư dân cuối cùng đã rời đi: đóng hợp đồng cũ để lần
                    // sử dụng tiếp theo phải thực hiện lại bước Thuê/Mua.
                    Contract contract = await _dbSet.FirstOrDefaultAsync(x =>
                        x.ContractId == contractResident.ContractId
                        && !x.IsDeleted);
                    if (contract != null)
                    {
                        contract.IsDeleted = true;
                        contract.ModifiedDate = DateTime.Now;
                        _dbSet.Update(contract);
                    }

                    await UpdateApartmentStatus(
                        contractResident.ContractId,
                        ApartmentStatusEnum.Available);
                }
            }

            await _condoContext.SaveChangesAsync();

            return cr.ContractId;
        }

        private async Task UpdateApartmentStatus(
            Guid contractId,
            ApartmentStatusEnum status)
        {
            Guid apartmentId = await _dbSet
                .Where(x => x.ContractId == contractId)
                .Select(x => x.ApartmentId)
                .FirstOrDefaultAsync();
            Apartment apartment = await _dbSetApartment.FirstOrDefaultAsync(x =>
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
