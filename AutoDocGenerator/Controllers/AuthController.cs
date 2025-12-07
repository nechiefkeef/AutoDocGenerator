using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace AutoDocGenerator.Controllers
{
    public class AuthController : Controller
    {
        /// <summary>
        /// Отображает страницу выбора провайдера для входа.
        /// </summary>
        [HttpGet]
        public IActionResult Login()
        {
            // Просто возвращает статическую страницу Login.cshtml
            return View();
        }

        /// <summary>
        /// Запускает процесс аутентификации через выбранного провайдера (GitHub или GitLab).
        /// </summary>
        [HttpPost] // Используем Post для большей безопасности
        public IActionResult ExternalLogin(string provider, string returnUrl = "/")
        {
            // Формируем RedirectUri, чтобы после входа вернуться на ту же страницу
            var redirectUrl = Url.Action("Index", "Home");
            var properties = new AuthenticationProperties { RedirectUri = redirectUrl };

            // Вызываем Challenge для указанного провайдера (например, "GitHub" или "GitLab")
            return Challenge(properties, provider);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
    }
}