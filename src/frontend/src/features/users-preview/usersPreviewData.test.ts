import { describe, expect, it } from 'vitest';
import { filterPreviewUsers, maskCitizenId, pagePreviewUsers, type PreviewUser } from './usersPreviewData';

const users: PreviewUser[] = [
  { id: '1', userName: 'admin', fullName: 'Quản trị Demo', email: 'admin@example.test', phoneNumber: '0900000000', citizenId: '000000001234', roles: ['ADMIN'], status: 'Active' },
  { id: '2', userName: 'lan.sales', fullName: 'Nguyễn Thị Lan', email: 'lan@example.test', phoneNumber: '0900000001', citizenId: '000000005678', roles: ['SALES'], status: 'Active' },
  { id: '3', userName: 'binh.acc', fullName: 'Trần Văn Bình', email: 'binh@example.test', phoneNumber: '0900000002', citizenId: '000000009999', roles: ['ACCOUNTING'], status: 'Locked' },
];

describe('user management preview data', () => {
  it('masks all but the last four CCCD digits', () => {
    expect(maskCitizenId('000000001234')).toBe('******1234');
  });

  it('combines keyword, status and role filters, including accent-insensitive names', () => {
    expect(filterPreviewUsers(users, { query: 'nguyen thi lan', status: 'Active', role: 'SALES' }).map(user => user.id)).toEqual(['2']);
    expect(filterPreviewUsers(users, { query: '5678', status: 'all', role: 'all' }).map(user => user.id)).toEqual(['2']);
    expect(filterPreviewUsers(users, { query: '0900000002', status: 'Locked', role: 'ACCOUNTING' }).map(user => user.id)).toEqual(['3']);
    expect(filterPreviewUsers(users, { query: 'lan', status: 'Locked', role: 'all' })).toEqual([]);
    expect(filterPreviewUsers([{ ...users[1], fullName: 'Đỗ An' }],
      { query: 'do an', status: 'all', role: 'all' })).toHaveLength(1);
  });

  it('paginates ten rows and clamps the requested page after filtering', () => {
    const twelve = Array.from({ length: 12 }, (_, index) => ({ ...users[1], id: String(index) }));
    expect(pagePreviewUsers(twelve, 1).items).toHaveLength(10);
    expect(pagePreviewUsers(twelve, 2)).toMatchObject({ page: 2, totalPages: 2, total: 12 });
    expect(pagePreviewUsers(twelve, 9)).toMatchObject({ page: 2, totalPages: 2 });
    expect(pagePreviewUsers([], 4)).toMatchObject({ page: 1, totalPages: 1, total: 0, items: [] });
  });
});
