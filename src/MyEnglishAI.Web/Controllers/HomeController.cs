using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Dashboard;

namespace MyEnglishAI.Web.Controllers;

public class HomeController(DashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await dashboard.GetAsync(ct));

    [IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true)]
    public IActionResult Error() => View("Message", "Đã xảy ra lỗi ngoài dự kiến");

    [IgnoreAntiforgeryToken]
    public IActionResult Status(int id) => View("Message", id switch
    {
        404 => "Không tìm thấy trang",
        400 => "Yêu cầu không hợp lệ hoặc đã hết hạn",
        _ => "Không thực hiện được yêu cầu",
    });
}
