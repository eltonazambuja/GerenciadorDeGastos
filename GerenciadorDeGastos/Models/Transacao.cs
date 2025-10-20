using GerenciadorDeGastos.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GerenciadorDeGastos.Models
{
    public class Transacao
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "A descrição é obrigatória.")]
        [StringLength(255)]
        public string Descricao { get; set; }

        [Required(ErrorMessage = "O valor é obrigatório.")]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Valor { get; set; }

        [Required(ErrorMessage = "A data é obrigatória.")]
        public DateTime Data { get; set; }

        [Required(ErrorMessage = "O tipo (Receita/Despesa) é obrigatório.")]
        [StringLength(10)]
        public string Tipo { get; set; }

        [Required(ErrorMessage = "A conta é obrigatória.")]
        public int? ContaId { get; set; }

        [ValidateNever]
        public Conta? Conta { get; set; }
    }
}