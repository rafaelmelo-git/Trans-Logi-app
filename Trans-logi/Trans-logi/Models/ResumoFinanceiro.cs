namespace Trans_logi.Models;

public record ResumoFinanceiro(
    decimal SaldoAtualRealizado,
    decimal TotalReceitasPagas,
    decimal TotalDespesasPagas,
    decimal TotalPendenteReceber,
    decimal TotalPendentePagar,
    decimal SaldoPrevisto
);

public record ProjecaoMensal(
    int Ano,
    int Mes,
    string NomeMes,
    decimal EntradasPrevistas,
    decimal SaidasPrevistas,
    decimal SaldoMesPrevisto,
    decimal SaldoAcumuladoPrevisto
);
