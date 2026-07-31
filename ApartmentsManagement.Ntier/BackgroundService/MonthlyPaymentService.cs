using BusinessLogicLayer;
using CommonDataLayer.Entities;
using Microsoft.AspNetCore.SignalR;

public class MonthlyPaymentService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    //private readonly IPaymentBL _paymentBL;
    //private readonly IHubContext<NotificationHub> _hubContext;
    //public MonthlyPaymentService(IPaymentBL paymentBL, IHubContext<NotificationHub> hubContext)
    //{
    //    _paymentBL = paymentBL;
    //    _hubContext = hubContext;
    //}

    public MonthlyPaymentService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;

            // Trong kỳ 1-10, bổ sung hóa đơn còn thiếu ngay cả khi server
            // không chạy đúng 00:00 ngày đầu tháng.
            if (now.Day <= 10)
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var paymentBL = scope.ServiceProvider.GetRequiredService<IPaymentBL>();
                    var residentBL = scope.ServiceProvider.GetRequiredService<IResidentBL>();
                    var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();

                    try
                    {
                        List<Payment> payments = await paymentBL.GeneratePayments();
                        foreach (Payment payment in payments)
                        {
                            var resident = residentBL.GetById(payment.ResidentId);
                            if (resident == null) continue;

                            // SignalR định danh người nhận bằng AccountId trong JWT.
                            await hubContext.Clients
                                .User(resident.AccountId.ToString())
                                .SendAsync(
                                    "Payment",
                                    payment.PaymentId,
                                    payment.Title);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Lỗi khi tạo payment: {ex.Message}");
                    }
                }
            }

            // Kiểm tra lại mỗi giờ; truy vấn theo tháng ngăn tạo trùng hóa đơn.
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}