namespace OpenPKO.Client.Features.Guild;

public record VaultLogRow(string Time, string? MemberName, bool IsDeposit, int? ItemId, long Amount);
