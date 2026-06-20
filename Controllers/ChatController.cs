using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RealTimeChatApp.Models;

[Authorize]
[Route("[controller]")]
public class ChatController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChatController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet("[action]")]
    public IActionResult Index(string username)
    {
        ViewBag.Username = username;
        return View();
    }

    [HttpGet("[action]")]
    public async Task<IActionResult> LoadMessages(
        string receiverId,
        int page = 1)
    {
        int pageSize = 20;

        var currentUser =
            _userManager.GetUserId(User);

        var messages =
            _context.ChatMessages
            .Where(x =>
                (x.SenderId == currentUser &&
                 x.ReceiverId == receiverId)
              ||
                (x.SenderId == receiverId &&
                 x.ReceiverId == currentUser))
            .OrderByDescending(x => x.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Json(messages);
    }
}