using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GerenciadorDeGastos.Models
{
    public class Conta
    {
        // Construtor: Inicializa a coleção Transacoes para evitar erro de validação
        public Conta()
        {
            Transacoes = new List<Transacao>();
        }

        // Chave Primária (PK)
        public int Id { get; set; }

        [Required(ErrorMessage = "O nome da conta é obrigatório.")]
        [StringLength(100)]
        public string Nome { get; set; }

        // Saldo
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Saldo { get; set; }

        // Chave Estrangeira (FK)
        public int UsuarioId { get; set; }

        // Propriedade de Navegação: Adicionar '?' para torná-la NULÁVEL
        // Resolve o erro: "The Usuario field is required."
        public Usuario? Usuario { get; set; }

        // Propriedade de Navegação: Inicializada no construtor
        // Resolve o erro: "The Transacoes field is required."
        public ICollection<Transacao> Transacoes { get; set; }
    }
}