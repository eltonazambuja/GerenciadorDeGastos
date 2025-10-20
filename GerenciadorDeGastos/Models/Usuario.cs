using GerenciadorDeGastos.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GerenciadorDeGastos.Models
{
    public class Usuario
    {
        // Construtor: Inicializa a coleção Contas para evitar erro de validação
        public Usuario()
        {
            Contas = new List<Conta>();
        }

        // Chave Primária (PK)
        public int Id { get; set; }

        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(100)]
        public string Nome { get; set; }

        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        [StringLength(150)]
        public string Email { get; set; }

        // Nulável (?): O valor é preenchido APENAS no Controller (com o hash)
        public string? SenhaHash { get; set; }

        // Propriedade de Navegação: Inicializada no construtor.
        public ICollection<Conta> Contas { get; set; }
    }
}