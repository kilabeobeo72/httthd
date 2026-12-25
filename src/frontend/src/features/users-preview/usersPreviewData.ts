export type PreviewRole = 'ADMIN' | 'SALES' | 'OPERATIONS' | 'ACCOUNTING' | 'LEGAL' | 'BOD';
export type PreviewStatus = 'Active' | 'Locked';

export type PreviewUser = {
  id: string;
  userName: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  citizenId: string;
  roles: PreviewRole[];
  status: PreviewStatus;
};

export type UserFilters = { query: string; status: PreviewStatus | 'all'; role: PreviewRole | 'all' };

export const roleLabels: Record<PreviewRole, string> = {
  ADMIN: 'Quản trị',
  SALES: 'Kinh doanh',
  OPERATIONS: 'Khai thác',
  ACCOUNTING: 'Kế toán',
  LEGAL: 'Pháp chế',
  BOD: 'Ban Giám đốc',
};

export const assignableRoles: PreviewRole[] = ['SALES', 'OPERATIONS', 'ACCOUNTING', 'LEGAL', 'BOD'];

const example = (id: number, userName: string, fullName: string, role: PreviewRole,
  status: PreviewStatus = 'Active'): PreviewUser => ({
  id: String(id), userName, fullName, email: `${userName}@example.test`,
  phoneNumber: `090000${String(id).padStart(4, '0')}`,
  citizenId: `00000000${String(id).padStart(4, '0')}`,
  roles: [role], status,
});

export const previewUsers: PreviewUser[] = [
  example(1, 'quantri', 'Quản trị hệ thống', 'ADMIN'),
  example(2, 'nguyen.lan', 'Nguyễn Thị Lan', 'SALES'),
  example(3, 'tran.binh', 'Trần Văn Bình', 'ACCOUNTING', 'Locked'),
  example(4, 'le.minh', 'Lê Quang Minh', 'OPERATIONS'),
  example(5, 'pham.ha', 'Phạm Thu Hà', 'LEGAL'),
  example(6, 'hoang.nam', 'Hoàng Đức Nam', 'SALES'),
  example(7, 'vo.thao', 'Võ Ngọc Thảo', 'BOD'),
  example(8, 'do.khanh', 'Đỗ Anh Khánh', 'OPERATIONS'),
  example(9, 'bui.mai', 'Bùi Thanh Mai', 'ACCOUNTING', 'Locked'),
  example(10, 'dang.viet', 'Đặng Quốc Việt', 'SALES'),
  example(11, 'ngo.ly', 'Ngô Hải Ly', 'LEGAL'),
  example(12, 'truong.son', 'Trương Hoài Sơn', 'OPERATIONS', 'Locked'),
  example(13, 'mai.yen', 'Mai Phương Yến', 'ACCOUNTING'),
];

export function maskCitizenId(citizenId: string): string {
  return `******${citizenId.slice(-4)}`;
}

function normalize(value: string): string {
  return value.toLocaleLowerCase('vi').normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/g, 'd');
}

export function filterPreviewUsers(users: PreviewUser[], filters: UserFilters): PreviewUser[] {
  const keywords = normalize(filters.query.trim()).split(/\s+/).filter(Boolean);
  return users.filter(user => {
    if (filters.status !== 'all' && user.status !== filters.status) return false;
    if (filters.role !== 'all' && !user.roles.includes(filters.role)) return false;
    if (keywords.length === 0) return true;
    const searchable = normalize([user.fullName, user.userName, user.email, user.citizenId,
      user.phoneNumber].join(' '));
    return keywords.every(keyword => searchable.includes(keyword));
  });
}

export function pagePreviewUsers(users: PreviewUser[], requestedPage: number, pageSize = 10) {
  const totalPages = Math.max(1, Math.ceil(users.length / pageSize));
  const page = Math.min(Math.max(1, requestedPage), totalPages);
  return { items: users.slice((page - 1) * pageSize, page * pageSize), page,
    total: users.length, totalPages };
}
