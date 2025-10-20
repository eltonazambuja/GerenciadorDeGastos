using GerenciadorDeGastos.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// O atributo [Authorize] BLOQUEIA todo o acesso. Apenas usuários logados podem acessar.
[Authorize(AuthenticationSchemes = "CookieAuth")]
public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    // Ação principal: Exibir o Saldo e o Resumo das Contas
    public async Task<IActionResult> Index()
    {
        // 1. Obter o ID do usuário logado (garantido pelo [Authorize])
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

        // Esta verificação é redundante após o [Authorize], mas aumenta a segurança
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int usuarioId))
        {
            return RedirectToAction("Logoff", "Usuario");
        }

        // 2. Buscar TODAS as Contas do usuário logado
        // O Include() garante que o EF Core traga os dados do usuário para o template (opcional, mas bom para referência)
        var contas = await _context.Contas
            .Include(c => c.Usuario)
            .Where(c => c.UsuarioId == usuarioId)
            .ToListAsync();

        // 3. Calcular o saldo total (para exibição na View)
        var saldoTotal = contas.Sum(c => c.Saldo);

        // Armazenar o saldo total na ViewBag para fácil acesso na View
        ViewBag.SaldoTotal = saldoTotal;

        // 4. Retorna a lista de Contas para a View Index
        return View(contas);
    }
}