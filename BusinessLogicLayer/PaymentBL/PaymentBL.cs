

using CommonDataLayer.DTO;
using CommonDataLayer.Entities;
using CommonDataLayer.Enum;
using DataAccessLayer;
using Microsoft.Extensions.Configuration;

namespace BusinessLogicLayer
{
    public class PaymentBL : BaseBL<Payment>, IPaymentBL
    {
        private readonly IPaymentDL _paymentDL;
        private readonly IContractDL _contractDL;
        private readonly IBookingDL _bookingDL;
        private readonly IConfiguration _configuration;

        public PaymentBL(IPaymentDL paymentDL, IContractDL contractDL, IBookingDL bookingDL,
            IConfiguration configuration) : base(paymentDL)
        {
            _paymentDL = paymentDL;
            _contractDL = contractDL;
            _bookingDL = bookingDL;
            _configuration = configuration;
        }

        public async Task<List<Payment>> GenerateBookingPayments()
        {
            List<Payment> payments = new List<Payment>();
            
            await _paymentDL.AddPaymentsAsync(payments);

            return payments;
        }

        public async Task<List<Payment>> GeneratePayments()
        {
            List<Payment> payments = new List<Payment>();
            var now = DateTime.Now;
            var periodStart = new DateTime(now.Year, now.Month, 1);
            var periodEnd = periodStart.AddMonths(1);
            var paymentDeadline = new DateTime(now.Year, now.Month, 10, 23, 59, 59);

            // Bổ sung hóa đơn thuê còn thiếu của tháng hiện tại.
            List<Contract> contracts = await _contractDL.GetListContractsWithoutCashType();
            foreach (Contract contract in contracts)
            {
                if (await _paymentDL.RentPaymentExistsAsync(
                    contract.ContractId, periodStart, periodEnd))
                    continue;

                Apartment? apartment = contract.Apartment;
                ContractResident? contractResident = contract.ContractResidents?
                    .FirstOrDefault(x => x.ResidentType == ResidentTypeEnum.HomeOwner);

                // Hợp đồng chưa đủ liên kết thì bỏ qua thay vì làm dừng cả tác vụ.
                if (apartment == null || contractResident == null)
                    continue;

                payments.Add(new Payment
                {
                    Title = $"Đóng tiền căn hộ {apartment.RoomNumber}",
                    ResidentId = contractResident.ResidentId,
                    ContractId = contract.ContractId,
                    Amount = apartment.RentPrice,
                    PaymentType = PaymentType.Rent,
                    PaymentStatus = PaymentStatus.Pending,
                    PaymentDeadline = paymentDeadline,
                    Description =
                        $"Tiền thuê căn hộ {apartment.RoomNumber} tháng {now:MM/yyyy}, hạn thanh toán ngày 10/{now:MM/yyyy}"
                });
            }

            // Tạo danh sách hóa đơn sử dụng dịch vụ
            List<Booking> bookings = await _bookingDL.GetListBookingsUnPaid();
            foreach (Booking booking in bookings)
            {
                Payment payment = GenerateBookingPayment(booking);

                payments.Add(payment);
            }

            await _paymentDL.AddPaymentsAsync(payments);

            return payments;
        }

        public FilterResult<PaymentListDto> FilterPayments(FilterData filterData)
            => _paymentDL.FilterPayments(filterData);

        public Task<List<PaymentInvoiceDto>> GetMyInvoices(Guid accountId)
            => _paymentDL.GetInvoicesByAccountIdAsync(accountId);

        public async Task<CheckoutResponseDto> Checkout(Guid accountId, CheckoutRequestDto request)
        {
            if (request.PaymentMethod is not PaymentMethodEnum.Cash and not PaymentMethodEnum.BankTransfer)
                throw new ArgumentException("Chỉ hỗ trợ thanh toán tiền mặt hoặc chuyển khoản");

            var transactionId = Guid.NewGuid();
            var referenceCode = $"ECOHOME-{DateTime.UtcNow:yyMMdd}-{transactionId.ToString("N")[..8].ToUpperInvariant()}";
            var payments = await _paymentDL.CheckoutAsync(
                accountId, request.PaymentIds, request.PaymentMethod, transactionId, referenceCode);
            var status = request.PaymentMethod == PaymentMethodEnum.Cash
                ? PaymentStatus.AwaitingCashConfirmation
                : PaymentStatus.AwaitingBankTransfer;

            return new CheckoutResponseDto
            {
                TransactionId = transactionId,
                ReferenceCode = referenceCode,
                TotalAmount = payments.Sum(x => x.Amount),
                Status = status,
                BankTransfer = request.PaymentMethod == PaymentMethodEnum.BankTransfer
                    ? CreateBankTransferInfo(referenceCode, payments.Sum(x => x.Amount))
                    : null
            };
        }

        public Task<int> ConfirmTransaction(Guid transactionId)
            => _paymentDL.ConfirmTransactionAsync(transactionId);

        private BankTransferInfoDto CreateBankTransferInfo(string referenceCode, decimal amount)
        {
            var section = _configuration.GetSection("BankTransfer");
            var qrCodeUrl = section["QrCodeUrl"];
            if (!string.IsNullOrWhiteSpace(qrCodeUrl))
            {
                var separator = qrCodeUrl.Contains('?') ? "&" : "?";
                qrCodeUrl = $"{qrCodeUrl}{separator}amount={amount:0.##}&addInfo={Uri.EscapeDataString(referenceCode)}&accountName={Uri.EscapeDataString(section["AccountName"] ?? string.Empty)}";
            }

            return new BankTransferInfoDto
            {
                BankName = section["BankName"],
                AccountNumber = section["AccountNumber"],
                AccountName = section["AccountName"],
                TransferContent = referenceCode,
                QrCodeUrl = qrCodeUrl
            };
        }

        public async Task<List<PaymentReportDto>> GetReport(DateTime startDate, DateTime endDate, string periodType)
        {
            if (startDate > endDate) throw new Exception("Ngày bắt đầu không được lớn hơn ngày kết thúc");

            if (periodType == "monthly")
            {
                return await _paymentDL.GetReportByMonthly(startDate, endDate);
            }
            else if (periodType == "weekly")
            {
                return await _paymentDL.GetReportByWeekly(startDate, endDate);
            }
            else
            {
                throw new Exception("Chỉ lọc theo tháng hoặc tuần");
            }
        }
    }
}
