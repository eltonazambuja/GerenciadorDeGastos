using BCrypt.Net;
using GerenciadorDeGastos.Models;
using GerenciadorDeGastos.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GerenciadorDeGastos.Controllers
{
    public class UsuarioController : Controller
    {
        private readonly AppDbContext _context;

        public UsuarioController(AppDbContext context)
        {
            _context = context;
        }

        // ------------------ AÇÕES DE LOGIN ------------------

        // GET: Exibe a tela de login
        public IActionResult Login()
        {
            ViewData["HideLayout"] = true;
            return View();
        }

        // POST: Processa a tentativa de login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string senha)
        {
            var usuario = await _context.Usuarios
                                        .FirstOrDefaultAsync(u => u.Email.ToUpper() == email.ToUpper());

            bool loginValido = false;

            if (usuario != null)
            {
                loginValido = BCrypt.Net.BCrypt.Verify(senha, usuario.SenhaHash);
            }

            if (loginValido)
            {
                // CRIAÇÃO DA SESSÃO (COOKIE)
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Name, usuario.Nome),
                    new Claim(ClaimTypes.Email, usuario.Email)
                };

                var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                };

                await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

                TempData["MensagemSucesso"] = $"Bem-vindo(a), {usuario.Nome}!";
                return RedirectToAction("Index", "Home");
            }
            else
            {
                TempData["MensagemErro"] = "Falha no Login. Verifique seu e-mail e senha.";
                ViewData["HideLayout"] = true;
                return View();
            }
        }

        // ------------------ AÇÕES DE CADASTRO ------------------

        // GET: Exibe a tela de cadastro
        public IActionResult Cadastro()
        {
            ViewData["HideLayout"] = true;
            return View();
        }

        // POST: Processa a criação de um novo usuário
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cadastro(Usuario usuario, string Senha)
        {
            // 1. Validar a Senha (Adiciona erro ao ModelState se vazia)
            if (string.IsNullOrEmpty(Senha))
            {
                // Adiciona um erro com a chave "Senha"
                ModelState.AddModelError("Senha", "A senha é obrigatória.");
            }

            // 2. Verifica se TODAS as validações (DataAnnotations + Senha) passaram
            if (ModelState.IsValid)
            {
                // 3. Verifica unicidade do E-mail (somente se a Senha e outros campos forem válidos)
                if (await _context.Usuarios.AnyAsync(u => u.Email.ToUpper() == usuario.Email.ToUpper()))
                {
                    ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
                    return View(usuario); // Retorna com o erro de email repetido
                }

                // 4. Salva o usuário no banco
                usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(Senha);

                _context.Usuarios.Add(usuario);
                await _context.SaveChangesAsync();

                // 5. Sucesso e Redirecionamento
                TempData["MensagemSucesso"] = "Cadastro realizado com sucesso! Faça seu login.";
                return RedirectToAction("Login");
            }

            // SE O CÓDIGO CHEGAR AQUI, O CADASTRO FALHOU (ModelState.IsValid é false).
            // O return View(usuario) recarrega a página E MOSTRA OS ERROS de validação.
            return View(usuario);
        }

        // ------------------ AÇÃO DE LOGOFF ------------------

        public async Task<IActionResult> Logoff()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            TempData["MensagemSucesso"] = "Sessão encerrada com sucesso.";
            return RedirectToAction("Login", "Usuario");
        }
    }
}