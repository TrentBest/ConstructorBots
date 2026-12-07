using TheSingularityWorkshop.Economy;

namespace ConstructorBots.Simulation;

/// <summary>
/// ConstructionBots adapter over Economy's fictional-currency ledger.
/// It owns game-facing project account registration and budget-ceiling policy;
/// Economy remains authoritative for balances, journal entries, and operation receipts.
/// Physical inventory, procurement fulfilment, and construction work remain outside this type.
/// </summary>
public sealed class ConstructionTreasury
{
    private readonly SimulationLedger _ledger = new();
    private readonly Dictionary<CapitalProjectId, RegisteredProject> _projects = new();

    public ConstructionTreasury(
        SimulatedCurrency currency,
        Guid treasuryAccountId,
        EconomyEntityId treasuryOwner)
    {
        ArgumentNullException.ThrowIfNull(currency);
        Currency = currency;
        TreasuryAccount = new SimulationAccount(treasuryAccountId, treasuryOwner, currency);
        _ledger.RegisterAccount(TreasuryAccount);
    }

    public SimulatedCurrency Currency { get; }
    public SimulationAccount TreasuryAccount { get; }
    public decimal TreasuryBalance => _ledger.GetBalance(TreasuryAccount.Id);

    /// <summary>Registers a project with an approved, same-currency budget snapshot.</summary>
    public SimulationAccount RegisterProject(
        CapitalProject project,
        ProjectBudgetBaseline approvedBudget,
        Guid accountId)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(approvedBudget);
        if (!approvedBudget.IsApproved)
            throw new InvalidOperationException("A project account requires an approved budget snapshot.");
        if (approvedBudget.ProjectId != project.Id)
            throw new InvalidOperationException("The project budget belongs to a different capital project.");
        if (approvedBudget.CurrencyId != Currency.Id)
            throw new InvalidOperationException("The project budget currency does not match the construction treasury.");
        if (_projects.ContainsKey(project.Id))
            throw new InvalidOperationException($"Project {project.Id.Value} is already registered.");

        var account = new SimulationAccount(accountId, project.Sponsor, Currency);
        _ledger.RegisterAccount(account);
        _projects.Add(project.Id, new RegisteredProject(project, approvedBudget, account));
        return account;
    }

    /// <summary>Registers a supplier/payee account in the construction scenario's currency.</summary>
    public SimulationAccount RegisterPayee(Guid accountId, EconomyEntityId owner)
    {
        var account = new SimulationAccount(accountId, owner, Currency);
        _ledger.RegisterAccount(account);
        return account;
    }

    /// <summary>Issues finite scenario capital. Calling policy remains the host's responsibility.</summary>
    public SimulationLedgerReceipt Capitalize(
        Guid operationId,
        SimulatedAmount amount,
        DateTimeOffset occurredAt)
    {
        EnsureCurrency(amount);
        return _ledger.Issue(operationId, TreasuryAccount.Id, amount, occurredAt);
    }

    /// <summary>
    /// Allocates treasury value to a project account, bounded by the approved baseline total.
    /// Exact retries are delegated to the ledger before evaluating the current remaining ceiling.
    /// </summary>
    public SimulationLedgerReceipt FundProject(
        Guid operationId,
        CapitalProjectId projectId,
        SimulatedAmount amount,
        DateTimeOffset occurredAt)
    {
        var project = ProjectById(projectId);
        EnsureCurrency(amount);

        if (_ledger.GetReceipt(operationId) is null)
        {
            var allocated = _ledger.GetEntries(project.Account.Id)
                .Where(entry => entry.Kind == SimulationLedgerOperationKind.Transfer && entry.Delta > 0m)
                .Sum(entry => entry.Delta);
            if (checked(allocated + amount.Value) > project.Budget.Total)
                throw new InvalidOperationException("Project funding cannot exceed the approved budget baseline total.");
        }

        return _ledger.Transfer(operationId, TreasuryAccount.Id, project.Account.Id, amount, occurredAt);
    }

    /// <summary>
    /// Pays a registered supplier/payee from project funds.
    /// This records fictional value movement only; it does not order or deliver physical goods.
    /// </summary>
    public SimulationLedgerReceipt PaySupplier(
        Guid operationId,
        CapitalProjectId projectId,
        Guid supplierAccountId,
        SimulatedAmount amount,
        DateTimeOffset occurredAt)
    {
        var project = ProjectById(projectId);
        EnsureCurrency(amount);
        return _ledger.Transfer(operationId, project.Account.Id, supplierAccountId, amount, occurredAt);
    }

    public decimal ProjectBalance(CapitalProjectId projectId) =>
        _ledger.GetBalance(ProjectById(projectId).Account.Id);

    public decimal AccountBalance(Guid accountId) => _ledger.GetBalance(accountId);

    public SimulationLedgerReceipt? GetReceipt(Guid operationId) => _ledger.GetReceipt(operationId);

    public IReadOnlyList<SimulationLedgerEntry> GetEntries(Guid accountId) =>
        _ledger.GetEntries(accountId);

    private RegisteredProject ProjectById(CapitalProjectId id) =>
        _projects.TryGetValue(id, out var project)
            ? project
            : throw new KeyNotFoundException($"Construction project {id.Value} is not registered.");

    private void EnsureCurrency(SimulatedAmount amount)
    {
        if (amount.CurrencyId != Currency.Id)
            throw new InvalidOperationException("The amount currency does not match the construction treasury.");
    }

    private sealed record RegisteredProject(
        CapitalProject Project,
        ProjectBudgetBaseline Budget,
        SimulationAccount Account);
}
