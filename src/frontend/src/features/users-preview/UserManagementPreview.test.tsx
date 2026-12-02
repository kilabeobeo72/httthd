import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { UserManagementPreview } from './UserManagementPreview';

describe('UserManagementPreview', () => {
  it('shows a clearly labeled sample list with masked CCCD and no edit or Admin mutation', () => {
    render(<UserManagementPreview/>);

    expect(screen.getByRole('heading', { name: 'Quản lý tài khoản người dùng' })).toBeInTheDocument();
    expect(screen.getByText(/Bản xem trước · Dữ liệu minh họa/i)).toBeInTheDocument();
    expect(screen.getByText('******0002')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /sửa thông tin/i })).not.toBeInTheDocument();
    const adminRow = screen.getByRole('row', { name: /admin.demo/i });
    expect(within(adminRow).queryByRole('button')).not.toBeInTheDocument();
  });

  it('filters the sample records and opens read-only create and lock dialogs', async () => {
    const user = userEvent.setup();
    render(<UserManagementPreview/>);

    await user.type(screen.getByRole('searchbox', { name: 'Tìm người dùng' }), 'nguyen lan');
    expect(screen.getAllByRole('row')).toHaveLength(2);
    expect(screen.getByText('Nguyễn Thị Lan')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Khóa tài khoản nguyen.lan' }));
    expect(screen.getByRole('dialog', { name: 'Khóa tài khoản' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Xác nhận khóa' })).toBeDisabled();
    await user.click(screen.getByRole('button', { name: 'Đóng' }));

    await user.click(screen.getByRole('button', { name: 'Thêm tài khoản mới' }));
    const createDialog = screen.getByRole('dialog', { name: 'Thêm tài khoản mới' });
    expect(createDialog).toBeInTheDocument();
    expect(within(createDialog).queryByRole('checkbox', { name: 'Quản trị' })).not.toBeInTheDocument();
    await user.click(within(createDialog).getByRole('checkbox', { name: 'Kinh doanh' }));
    await user.click(within(createDialog).getByRole('checkbox', { name: 'Kế toán' }));
    expect(within(createDialog).getByRole('checkbox', { name: 'Kinh doanh' })).toBeChecked();
    expect(within(createDialog).getByRole('checkbox', { name: 'Kế toán' })).toBeChecked();
    expect(screen.getByRole('button', { name: 'Tạo tài khoản' })).toBeDisabled();
  }, 15_000);

  it('previews loading, list error, and operation results without changing account data', async () => {
    const user = userEvent.setup();
    render(<UserManagementPreview/>);
    const state = screen.getByRole('combobox', { name: 'Trạng thái minh họa' });

    await user.selectOptions(state, 'loading');
    expect(screen.getByText('Đang tải danh sách tài khoản')).toBeInTheDocument();
    await user.selectOptions(state, 'listError');
    expect(screen.getByText('Không tải được danh sách tài khoản')).toBeInTheDocument();
    await user.selectOptions(state, 'success');
    await user.click(screen.getByRole('button', { name: 'Thêm tài khoản mới' }));
    expect(screen.getByRole('status')).toHaveTextContent('Minh họa kết quả thành công');
    await user.click(screen.getByRole('button', { name: 'Đóng' }));
    await user.selectOptions(state, 'actionError');
    await user.click(screen.getByRole('button', { name: 'Thêm tài khoản mới' }));
    expect(screen.getByRole('alert')).toHaveTextContent('Minh họa lỗi thao tác');
    expect(screen.getByText('13')).toBeInTheDocument();
  }, 15_000);
});
