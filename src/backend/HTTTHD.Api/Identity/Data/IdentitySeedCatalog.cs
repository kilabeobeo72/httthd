namespace HTTTHD.Api.Identity.Data;

internal static class IdentitySeedCatalog
{
    internal sealed record RoleSpec(string Code, string Name, string Description, string[] Permissions);
    internal sealed record PermissionSpec(string Code, string Name, bool RequiresContext = false);

    internal static readonly PermissionSpec[] Permissions =
    [
        new("AUTH_CHANGE_PASSWORD", "Đổi mật khẩu cá nhân"),
        new("USER_VIEW", "Xem người dùng"),
        new("USER_CREATE", "Tạo tài khoản thường"),
        new("USER_RESET_PASSWORD", "Đặt lại mật khẩu"),
        new("USER_LOCK", "Khóa hoặc mở khóa tài khoản"),
        new("ROLE_VIEW", "Xem vai trò"),
        new("ROLE_MANAGE", "Quản lý vai trò"),
        new("ROLE_ASSIGN", "Gán vai trò"),
        new("PERM_ASSIGN", "Cấu hình quyền vai trò"),
        new("AUDIT_VIEW", "Xem nhật ký kiểm toán"),
        new("WORKFLOW_CONFIG", "Cấu hình quy trình"),
        new("NOTIFICATION_VIEW", "Xem thông báo"),
        new("CUSTOMER_VIEW", "Xem khách hàng", true),
        new("CUSTOMER_MANAGE", "Quản lý khách hàng", true),
        new("CONTRACT_VIEW", "Xem hợp đồng", true),
        new("CONTRACT_CREATE", "Tạo hợp đồng"),
        new("CONTRACT_UPDATE", "Cập nhật hợp đồng", true),
        new("CONTRACT_SUBMIT", "Trình duyệt hợp đồng", true),
        new("ANNEX_CREATE", "Tạo phụ lục", true),
        new("CONTRACT_CANCEL", "Hủy hợp đồng", true),
        new("PRICELIST_VIEW", "Xem bảng giá", true),
        new("PRICELIST_CREATE", "Tạo bảng giá"),
        new("PRICELIST_UPDATE", "Cập nhật bảng giá", true),
        new("PRICELIST_SUBMIT", "Trình duyệt bảng giá", true),
        new("VOLUME_VIEW", "Xem sản lượng", true),
        new("VOLUME_INPUT", "Nhập sản lượng", true),
        new("VOLUME_LOCK", "Khóa kỳ sản lượng", true),
        new("VOLUME_UNLOCK", "Mở lại kỳ sản lượng đã khóa", true),
        new("VOLUME_CONFIRM_SUBMIT", "Đối soát và gửi duyệt sản lượng", true),
        new("PAYMENT_VIEW", "Xem bảng thanh toán", true),
        new("PAYMENT_CREATE", "Tạo bảng thanh toán", true),
        new("PAYMENT_UPDATE", "Cập nhật bảng thanh toán", true),
        new("PAYMENT_SUBMIT", "Trình duyệt bảng thanh toán", true),
        new("PAYMENT_ADJUST", "Điều chỉnh bảng thanh toán", true),
        new("APPROVAL_ACTION", "Thực hiện bước phê duyệt", true),
        new("ESIGN_REQUEST", "Gửi ký điện tử", true)
    ];

    private static readonly string[] Administration =
    [
        "AUTH_CHANGE_PASSWORD", "USER_VIEW", "USER_CREATE", "USER_RESET_PASSWORD", "USER_LOCK",
        "ROLE_VIEW", "ROLE_MANAGE", "ROLE_ASSIGN", "PERM_ASSIGN", "AUDIT_VIEW", "WORKFLOW_CONFIG",
            "NOTIFICATION_VIEW", "CUSTOMER_VIEW", "CONTRACT_VIEW", "PRICELIST_VIEW", "VOLUME_VIEW", "VOLUME_UNLOCK",
        "PAYMENT_VIEW"
    ];

    internal static readonly RoleSpec[] Roles =
    [
        new("ADMIN", "Quản trị hệ thống", "Quản lý tài khoản, vai trò, quyền, audit và cấu hình", Administration),
        new("SALES", "Phòng Kinh doanh", "Khách hàng, hợp đồng, phụ lục và bảng giá",
        [
            "AUTH_CHANGE_PASSWORD", "NOTIFICATION_VIEW", "CUSTOMER_VIEW", "CUSTOMER_MANAGE",
            "CONTRACT_VIEW", "CONTRACT_CREATE", "CONTRACT_UPDATE", "CONTRACT_SUBMIT",
            "ANNEX_CREATE", "CONTRACT_CANCEL", "PRICELIST_VIEW", "PRICELIST_CREATE",
            "PRICELIST_UPDATE", "PRICELIST_SUBMIT", "VOLUME_VIEW", "PAYMENT_VIEW", "APPROVAL_ACTION"
        ]),
        new("OPERATIONS", "Phòng Khai thác", "Sản lượng và đối soát",
        [
            "AUTH_CHANGE_PASSWORD", "NOTIFICATION_VIEW", "CUSTOMER_VIEW", "CONTRACT_VIEW",
            "PRICELIST_VIEW", "VOLUME_VIEW", "VOLUME_INPUT", "VOLUME_LOCK", "VOLUME_UNLOCK",
            "VOLUME_CONFIRM_SUBMIT", "PAYMENT_VIEW", "APPROVAL_ACTION"
        ]),
        new("ACCOUNTING", "Phòng Kế toán", "Bảng thanh toán và ký điện tử",
        [
            "AUTH_CHANGE_PASSWORD", "NOTIFICATION_VIEW", "CUSTOMER_VIEW", "CONTRACT_VIEW",
            "PRICELIST_VIEW", "VOLUME_VIEW", "PAYMENT_VIEW", "PAYMENT_CREATE", "PAYMENT_UPDATE",
            "PAYMENT_SUBMIT", "PAYMENT_ADJUST", "APPROVAL_ACTION", "ESIGN_REQUEST"
        ]),
        new("LEGAL", "Phòng Pháp chế", "Rà soát pháp lý và phê duyệt",
        [
            "AUTH_CHANGE_PASSWORD", "NOTIFICATION_VIEW", "CUSTOMER_VIEW", "CONTRACT_VIEW",
            "PRICELIST_VIEW", "APPROVAL_ACTION"
        ]),
        new("BOD", "Ban Giám đốc", "Phê duyệt cấp cao",
        [
            "AUTH_CHANGE_PASSWORD", "NOTIFICATION_VIEW", "CUSTOMER_VIEW", "CONTRACT_VIEW",
            "PRICELIST_VIEW", "VOLUME_VIEW", "PAYMENT_VIEW", "APPROVAL_ACTION", "ESIGN_REQUEST"
        ])
    ];
}
