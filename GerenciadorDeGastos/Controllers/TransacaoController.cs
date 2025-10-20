using GerenciadorDeGastos.Data;
using GerenciadorDeGastos.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // Necessário para SelectList (Dropdown)
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[Authorize(AuthenticationSchemes = "CookieAuth")]
public class TransacaoController : Controller
{
    private readonly AppDbContext _context;

    public TransacaoController(AppDbContext context)
    {
        _context = context;
    }

    // --------------------------------------------------------
    //                  AÇÃO CRIAR TRANSAÇÃO (GET)
    // --------------------------------------------------------
    // Exibe o formulário e carrega a lista de contas do usuário logado
    public async Task<IActionResult> Criar()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int usuarioId))
        {
            TempData["MensagemErro"] = "Sua sessão expirou. Faça login novamente.";
            return RedirectToAction("Logoff", "Usuario");
        }

        // 1. Buscar todas as contas do usuário para preencher o Dropdown
        var contas = await _context.Contas
            .Where(c => c.UsuarioId == usuarioId)
            .OrderBy(c => c.Nome)
            .ToListAsync();

        if (!contas.Any())
        {
            TempData["MensagemAviso"] = "Você precisa cadastrar pelo menos uma conta antes de criar uma transação.";
            return RedirectToAction("Criar", "Conta");
        }

        // 2. Cria a lista para o Dropdown (ViewBag.Contas)
        ViewBag.Contas = new SelectList(contas, "Id", "Nome");

        ViewData["Title"] = "Nova Transação";

        // Retorna a View com valores iniciais: Tipo=Despesa, Data=Hoje
        return View(new Transacao { Tipo = "Despesa", Data = DateTime.Now });
    }

    // --------------------------------------------------------
    //                  AÇÃO CRIAR TRANSAÇÃO (POST)
    // --------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Criar(Transacao transacao)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        int usuarioId;

        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out usuarioId))
        {
            TempData["MensagemErro"] = "Sua sessão é inválida. Faça login novamente.";
            return RedirectToAction("Logoff", "Usuario");
        }

        // 1. Garante que a conta selecionada existe e pertence ao usuário logado
        var conta = await _context.Contas
                                  .FirstOrDefaultAsync(c => c.Id == transacao.ContaId && c.UsuarioId == usuarioId);

        if (conta == null)
        {
            TempData["MensagemErro"] = "Conta selecionada não existe ou não pertence a você.";
            return RedirectToAction("Index", "Home");
        }

        if (ModelState.IsValid)
        {
            // 2. Determina o valor a ser somado ou subtraído do saldo
            decimal valorComSinal = transacao.Valor;
            if (transacao.Tipo == "Despesa")
            {
                // Converte o valor para negativo para subtrair do saldo
                valorComSinal = -transacao.Valor;
            }

            // 3. Atualiza o saldo da conta no objeto Conta
            conta.Saldo += valorComSinal;
            _context.Contas.Update(conta); // Marca o objeto Conta como modificado

            // 4. Salva a nova Transacao (mantém o histórico)
            _context.Transacoes.Add(transacao);

            // 5. Salva todas as mudanças no banco (Transacao + Conta atualizada)
            await _context.SaveChangesAsync();

            TempData["MensagemSucesso"] = $"Transação de {transacao.Tipo} salva com sucesso! Saldo de {conta.Nome} atualizado.";

            return RedirectToAction("Index", "Home");
        }

        // Se falhar a validação, recarrega a lista de contas para o Dropdown antes de retornar a View
        var contas = await _context.Contas.Where(c => c.UsuarioId == usuarioId).OrderBy(c => c.Nome).ToListAsync();
        ViewBag.Contas = new SelectList(contas, "Id", "Nome", transacao.ContaId);

        return View(transacao);
    }
    // --------------------------------------------------------
    //                  AÇÃO EXTRATO (GET)
    // --------------------------------------------------------
    public async Task<IActionResult> Extrato(int id)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int usuarioId))
        {
            return RedirectToAction("Logoff", "Usuario");
        }

        // 1. Buscar a conta específica e suas transações
        var conta = await _context.Contas
            .Include(c => c.Transacoes.OrderByDescending(t => t.Data)) // Inclui as transações ordenadas por data
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId);

        if (conta == null)
        {
            TempData["MensagemErro"] = "Conta não encontrada ou não pertence a você.";
            return RedirectToAction("Index", "Home");
        }

        // 2. Passar os dados para a View
        ViewBag.ContaNome = conta.Nome;
        ViewBag.SaldoAtual = conta.Saldo;
        ViewData["Title"] = $"Extrato: {conta.Nome}";

        // Passamos a lista de transações para a View
        return View(conta.Transacoes.ToList());
    }
    // --------------------------------------------------------
    //                  AÇÃO EXCLUIR (GET) - Confirmação
    // --------------------------------------------------------
    public async Task<IActionResult> ExcluirTransacao(int? id)
    {
        if (id == null) return NotFound();

        var transacao = await _context.Transacoes
            .Include(t => t.Conta) // Inclui a conta para verificar a propriedade
            .FirstOrDefaultAsync(t => t.Id == id);

        // Verifica se a transação existe e se pertence ao usuário logado
        if (transacao == null || transacao.Conta?.UsuarioId != int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)))
        {
            TempData["MensagemErro"] = "Transação não encontrada ou acesso negado.";
            return RedirectToAction("Index", "Home");
        }

        ViewData["Title"] = "Confirmar Exclusão";
        return View(transacao);
    }

    // --------------------------------------------------------
    //                  AÇÃO EXCLUIR (POST) - Execução
    // --------------------------------------------------------
    [HttpPost, ActionName("ExcluirTransacao")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarExclusaoTransacao(int id)
    {
        var transacao = await _context.Transacoes
            .Include(t => t.Conta)
            .FirstOrDefaultAsync(t => t.Id == id);

        // Validação de segurança
        if (transacao == null || transacao.Conta?.UsuarioId != int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)))
        {
            TempData["MensagemErro"] = "Erro de segurança ao tentar excluir transação.";
            return RedirectToAction("Index", "Home");
        }

        // 1. REVERTER O SALDO
        decimal valorReversao = transacao.Valor;

        // Se a transação original foi RECEITA, a reversão deve SUBTRAIR
        if (transacao.Tipo == "Receita")
        {
            transacao.Conta.Saldo -= valorReversao;
        }
        // Se a transação original foi DESPESA, a reversão deve SOMAR
        else if (transacao.Tipo == "Despesa")
        {
            transacao.Conta.Saldo += valorReversao;
        }

        // 2. Remove a Transacao e atualiza o saldo da conta
        _context.Transacoes.Remove(transacao);
        _context.Contas.Update(transacao.Conta); // Marca a conta para atualização
        await _context.SaveChangesAsync();

        TempData["MensagemSucesso"] = $"Transação de {transacao.Tipo} revertida e excluída com sucesso!";

        // Redireciona de volta para o extrato da conta
        return RedirectToAction("Extrato", new { id = transacao.ContaId });
    }
}