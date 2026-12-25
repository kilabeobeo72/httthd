namespace HTTTHD.Api.Identity.Data;

internal static class IdentityDemoAccountCatalog
{
    internal sealed record AccountSpec(string UserName, string FullName, string LegacyName, string RoleCode,
        string CitizenId, string PhoneNumber, bool IsLocked = false)
    {
        internal string Email => $"{UserName}@example.test";
    }

    internal static readonly AccountSpec[] Accounts =
    [
        new("demo.sales", "Nguyễn Minh Anh", "Kinh doanh Demo", "SALES", "000000000101", "0000000101"),
        new("demo.operations", "Trần Quốc Bảo", "Khai thác Demo", "OPERATIONS", "000000000102", "0000000102"),
        new("demo.accounting", "Lê Thu Hà", "Kế toán Demo", "ACCOUNTING", "000000000103", "0000000103"),
        new("demo.legal", "Phạm Ngọc Lan", "Pháp chế Demo", "LEGAL", "000000000104", "0000000104"),
        new("demo.bod", "Vũ Đức Thành", "Ban Giám đốc Demo", "BOD", "000000000105", "0000000105"),
        new("demo.locked", "Đỗ Thanh Bình", "Tài khoản khóa Demo", "SALES", "000000000106", "0000000106", true)
    ];
}
