using GYM.BLL.Repositories.Interfaces;
using GYM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GYM.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public HomeController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.Now;

            var allMembers = await _unitOfWork.Members.GetAllAsync("Memberships");
            var totalMembers = allMembers.Count();
            var activeMembers = allMembers.Count(m => m.Memberships.Any(ms => ms.EndDate > now));

            var allTrainers = await _unitOfWork.Trainers.GetAllAsync();
            var trainersCount = allTrainers.Count();

            var allSessions = await _unitOfWork.Sessions.GetAllAsync();
            var upcomingSessions = allSessions.Count(s => s.StartDate > now);
            var ongoingSessions = allSessions.Count(s => s.StartDate <= now && s.EndDate >= now);
            var completedSessions = allSessions.Count(s => s.EndDate < now);

            var model = new HomeViewModel
            {
                TotalMembers = totalMembers,
                ActiveMembers = activeMembers,
                TrainersCount = trainersCount,
                UpcomingSessionsCount = upcomingSessions,
                OngoingSessionsCount = ongoingSessions,
                CompletedSessionsCount = completedSessions
            };

            return View(model);
        }
    }
}
