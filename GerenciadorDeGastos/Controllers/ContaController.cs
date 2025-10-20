using GerenciadorDeGastos.Data;
using GerenciadorDeGastos.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

// Bloqueia todo o acesso ao Controller para usuários não logados.
[Authorize(AuthenticationSchemes = "CookieAuth")]
public class ContaController : Controller
{
    private readonly AppDbContext _context;

    public ContaController(AppDbContext context)
    {
        _context = context;
    }

    // --------------------------------------------------------
    //                  AÇÃO CRIAR CONTA (GET)
    // --------------------------------------------------------
    // Exibe o formulário de cadastro de conta
    public IActionResult Criar()
    {
        ViewData["Title"] = "Nova Conta";
        return View();
    }

    // --------------------------------------------------------
    //                  AÇÃO CRIAR CONTA (POST)
    // --------------------------------------------------------
    // Processa o formulário e salva a nova conta
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(Conta conta)
    {
        // 1. Obter o ID do usuário logado (segurança: garante que a conta pertence a quem está logado)
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int usuarioId))
        {
            // Caso de falha de sessão (embora o [Authorize] já evite isso)
            TempData["MensagemErro"] = "Sua sessão é inválida. Faça login novamente.";
            return RedirectToAction("Logoff", "Usuario");
        }

        // 2. Atribuir o ID do usuário à conta
        // Isso preenche a Chave Estrangeira (FK) antes da validação final do Model.
        conta.UsuarioId = usuarioId;

        // 3. Validação do Model (Nome e Saldo)
        if (ModelState.IsValid)
        {
            // 4. Salva no banco de dados
            _context.Contas.Add(conta);
            await _context.SaveChangesAsync();

            TempData["MensagemSucesso"] = $"Conta '{conta.Nome}' criada com sucesso!";

            // 5. Redireciona para a tela inicial para ver o saldo atualizado.
            return RedirectToAction("Index", "Home");
        }

        // Se houver erro de validação, retorna a View com as mensagens de erro
        return View(conta);
    }

    // --------------------------------------------------------
    //                  AÇÃO EXCLUIR (GET) - Confirmação
    // --------------------------------------------------------
    // Exibe a tela de confirmação para exclusão de uma conta
    public async Task<IActionResult> Excluir(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int usuarioId))
        {
            return RedirectToAction("Logoff", "Usuario");
        }

        // Busca a conta pelo ID, garantindo que ela pertence ao usuário logado
        var conta = await _context.Contas
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId);

        if (conta == null)
        {
            return NotFound();
        }

        ViewData["Title"] = $"Excluir Conta: {conta.Nome}";
        return View(conta);
    }
    // --------------------------------------------------------
    //                  AÇÃO EXCLUIR (POST) - Execução
    // --------------------------------------------------------
    // Confirma a exclusão da conta
    [HttpPost, ActionName("Excluir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarExclusao(int id)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int usuarioId))
        {
            return RedirectToAction("Logoff", "Usuario");
        }

        var conta = await _context.Contas
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId);

        if (conta == null)
        {
            return NotFound();
        }

        _context.Contas.Remove(conta);
        await _context.SaveChangesAsync();

        TempData["MensagemSucesso"] = $"Conta '{conta.Nome}' excluída com sucesso! O saldo consolidado foi atualizado.";
        return RedirectToAction("Index", "Home");
    }
}
