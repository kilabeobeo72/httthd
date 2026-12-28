import type { WorkItem } from '../workflow/PersonalTasks';
import { errorText } from '../userError';
import { personName } from '../displayText';
import { lazy, Suspense, useEffect, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { BrandPanel } from './BrandPanel';
import { ChangePassword } from './ChangePassword';
import { ConfirmLogout } from './ConfirmLogout';
import { LoginForm } from './LoginForm';
import type { AuthGateway, Session } from './authGateway';
import type { UserGateway } from '../users/userGateway';
import type { RoleGateway } from '../roles/roleGateway';
import type { CustomerGateway } from '../customers/customerGateway';
import type { ContractGateway } from '../contracts/contractGateway';

const DemoUsers = import.meta.env.DEV
  ? lazy(async () => ({ default: (await import('../users-preview/UserManagementPreview')).UserManagementPreview }))
  : null;
const RealUsers = lazy(async () => ({ default: (await import('../users/UserManagement')).UserManagement }));
const RealRoles = lazy(async () => ({ default: (await import('../roles/RoleManagement')).RoleManagement }));
const RealCustomers = lazy(async () => ({ default: (await import('../customers/CustomerManagement')).CustomerManagement }));
const RealContracts = lazy(async () => ({ default: (await import('../contracts/ContractManagement')).ContractManagement }));
const RealWorkflow = lazy(async () => ({ default: (await import('../workflow/WorkflowManagement')).WorkflowManagement }));

type AppTab = 'users' | 'roles' | 'customers' | 'contracts' | 'workflow' | 'approvals' | 'payments' | 'signing' | 'assistant' | 'prices' | 'volume';

export function AuthApp({
  gateway,
  userGateway,
  roleGateway,
  customerGateway,
  contractGateway,
}: {
  gateway: AuthGateway;
  userGateway?: UserGateway;
  roleGateway?: RoleGateway;
  customerGateway?: CustomerGateway;
  contractGateway?: ContractGateway;
}) {
  const [session, setSession] = useState<Session | null | undefined>(undefined);
  const [notice, setNotice] = useState('');
  const [changing, setChanging] = useState(false);
  const [logoutError, setLogoutError] = useState('');
  const [confirmingLogout, setConfirmingLogout] = useState(false);
  const [loggingOut, setLoggingOut] = useState(false);
  const [work, setWork] = useState<WorkItem>();
  const [currentTab, setCurrentTab] = useState<AppTab>('approvals');

  useEffect(() => {
    let active = true;
    gateway.currentSession().then(value => { if (active) setSession(value); }).catch(() => { if (active) setSession(null); });
    return () => { active = false; };
  }, [gateway]);

  useEffect(() => {
    if (!session) return;
    let active = true;
    const checkSession = () => {
      gateway.currentSession().then(value => {
        if (!active) return;
        if (value === null) {
          setSession(null);
          setChanging(false);
          setConfirmingLogout(false);
          setLoggingOut(false);
          setLogoutError('');
          setNotice('Phiên làm việc đã hết hạn.');
        } else if (value.kind !== session.kind || value.displayName !== session.displayName ||
                   value.permissions.join(',') !== session.permissions.join(',')) {
          setSession(value);
        }
      }).catch(() => {});
    };
    window.addEventListener('focus', checkSession);
    return () => { active = false; window.removeEventListener('focus', checkSession); };
  }, [gateway, session]);

  useEffect(() => {
    const expired = () => {
      setSession(null);
      setChanging(false);
      setConfirmingLogout(false);
      setLoggingOut(false);
      setLogoutError('');
      setNotice('Phiên làm việc đã hết hạn.');
    };
    window.addEventListener('auth:expired', expired);
    return () => window.removeEventListener('auth:expired', expired);
  }, []);

  async function logout() {
    setLogoutError('');
    setLoggingOut(true);
    try { await gateway.logout(); setSession(null); setChanging(false); setNotice('Đã đăng xuất.'); }
    catch (cause) { setLogoutError(errorText(cause, 'Không thể đăng xuất.')); }
    finally { setLoggingOut(false); setConfirmingLogout(false); }
  }

  const permissions = session?.permissions ?? [];
  const canViewUsers = permissions.includes('USER_VIEW');
  const canViewRoles = permissions.includes('ROLE_VIEW');
  const canViewCustomers = permissions.includes('CUSTOMER_VIEW');
  const canViewContracts = permissions.includes('CONTRACT_VIEW');
  const canConfigureWorkflow = permissions.includes('WORKFLOW_CONFIG');
  const canViewPayments = permissions.includes('PAYMENT_VIEW');
  const canViewSigning =
    permissions.includes('ESIGN_REQUEST') || canViewContracts || canViewPayments;
  const canViewPrices = permissions.includes('PRICELIST_VIEW');
  const canViewVolume = permissions.includes('VOLUME_VIEW');
  const canUseAssistant = canViewContracts || canViewPayments;
  const canViewApprovals = canViewContracts || canViewPayments || canViewPrices || canViewVolume;
  const visibleItems = [
    canViewCustomers && 'customers',
    canViewContracts && 'contracts',
    canViewPayments && 'payments',
    canViewSigning && 'signing',
    canViewPrices && 'prices',
    canViewVolume && 'volume',
    canUseAssistant && 'assistant',
    canViewUsers && 'users',
    canViewRoles && 'roles',
    canConfigureWorkflow && 'workflow',
    canViewApprovals && 'approvals',
  ].filter((item): item is AppTab => Boolean(item));

  const isTabAllowed = (tab: AppTab) =>
    (tab === 'users' && canViewUsers) ||
    (tab === 'roles' && canViewRoles) ||
    (tab === 'customers' && canViewCustomers) ||
    (tab === 'contracts' && canViewContracts) ||
    (tab === 'payments' && canViewPayments) ||
    (tab === 'signing' && canViewSigning) ||
    (tab === 'prices' && canViewPrices) ||
    (tab === 'volume' && canViewVolume) ||
    (tab === 'assistant' && canUseAssistant) ||
    (tab === 'workflow' && canConfigureWorkflow) ||
    (tab === 'approvals' && canViewApprovals);

  const fallbackTab: AppTab = canViewApprovals ? 'approvals' : canViewUsers
    ? 'users'
    : canViewRoles
      ? 'roles'
      : canViewCustomers
        ? 'customers'
      : canViewContracts ? 'contracts' : canViewPayments ? 'payments' : canViewSigning ? 'signing' : canViewPrices ? 'prices' : canViewVolume ? 'volume' : canConfigureWorkflow ? 'workflow' : 'approvals';
  const activeTab: AppTab = isTabAllowed(currentTab) ? currentTab : fallbackTab;

  useEffect(() => {
    if (!session || session.kind !== 'normal') {
      document.title = 'Đăng nhập | ABC Logistics';
      return;
    }
    const titles: Record<AppTab, string> = {
      customers: 'Quản lý khách hàng | ABC Logistics',
      contracts: 'Quản lý hợp đồng | ABC Logistics',
      users: 'Quản lý người dùng | ABC Logistics',
      roles: 'Vai trò & phân quyền | ABC Logistics',
      workflow: 'Cấu hình phê duyệt | ABC Logistics',
      approvals: 'Công việc của tôi | ABC Logistics',
      payments: 'Thanh toán | ABC Logistics',
      signing: 'Ký & phát hành | ABC Logistics',
      prices: 'Bảng giá | ABC Logistics',
      volume: 'Sản lượng | ABC Logistics',
      assistant: 'Trợ lý tiến độ | ABC Logistics',
    };
    document.title = titles[activeTab];
  }, [session, activeTab]);

  if (session === undefined) return <div className="app-loading" role="status">Đang kiểm tra phiên làm việc...</div>;
  const modalOpen = !!session && (session.kind === 'restricted' || changing || confirmingLogout);
  const UsersComponent = userGateway ? RealUsers : (DemoUsers ?? RealUsers);

  const handleNavigateTab = (tab: string, item?: WorkItem) => {
    setWork(item);
    if (tab === 'users' && canViewUsers) setCurrentTab('users');
    else if (tab === 'roles' && canViewRoles) setCurrentTab('roles');
    else if (tab === 'customers' && canViewCustomers) setCurrentTab('customers');
    else if (tab === 'contracts' && canViewContracts) setCurrentTab('contracts');
    else if (tab === 'workflow' && canConfigureWorkflow) setCurrentTab('workflow');
    else if (tab === 'payments' && canViewPayments) setCurrentTab('payments');
    else if (tab === 'signing' && canViewSigning) setCurrentTab('signing');
    else if (tab === 'prices' && canViewPrices) setCurrentTab('prices');
    else if (tab === 'volume' && canViewVolume) setCurrentTab('volume');
    else if (tab === 'assistant' && canUseAssistant) setCurrentTab('assistant');
    else if (tab === 'approvals' && canViewApprovals) setCurrentTab('approvals');
  };

  const sessionControls = session
    ? {
        displayName: personName(session.displayName),
        onChangePassword: () => { setLogoutError(''); setChanging(true); },
        onLogout: () => setConfirmingLogout(true),
        logoutError,
      }
    : undefined;

  return <div className={session?.kind === 'normal' ? 'demo-app' : 'auth-shell'}>
    {session?.kind === 'normal' ? <div inert={modalOpen} aria-hidden={modalOpen}>
      {visibleItems.length === 0 ? <main className="app-loading">
        <p>Bạn chưa có quyền sử dụng chức năng quản trị hệ thống.</p>
        <button type="button" onClick={() => setChanging(true)}>Đổi mật khẩu</button>
        <button type="button" onClick={() => setConfirmingLogout(true)}>Đăng xuất</button>
      </main> : activeTab === 'workflow' || activeTab === 'approvals' || activeTab === 'payments' || activeTab === 'signing' || activeTab === 'assistant' || activeTab === 'prices' || activeTab === 'volume' ? (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở quy trình phê duyệt...</div>}>
          <RealWorkflow initialWork={work} key={session.accountId + ':' + activeTab + ':' + (work?.id ?? '')} mode={activeTab} accountId={session.accountId} permissions={permissions}
            visibleNavItems={visibleItems} sessionControls={sessionControls} onNavigateTab={handleNavigateTab} />
        </Suspense>
      ) : activeTab === 'contracts' ? (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý hợp đồng...</div>}>
          <RealContracts initialWork={work}
            gateway={contractGateway}
            customerGateway={customerGateway}
            permissions={permissions}
            accountId={session.accountId}
            visibleNavItems={visibleItems}
            sessionControls={sessionControls}
            onNavigateTab={handleNavigateTab}
          />
        </Suspense>
      ) : activeTab === 'customers' ? (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý khách hàng...</div>}>
          <RealCustomers
            gateway={customerGateway}
            permissions={permissions}
            visibleNavItems={visibleItems}
            sessionControls={sessionControls}
            onNavigateTab={handleNavigateTab}
          />
        </Suspense>
      ) : activeTab === 'roles' ? (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý vai trò...</div>}>
          <RealRoles
            gateway={roleGateway}
            grantedPermissions={permissions}
            visibleNavItems={visibleItems}
            sessionControls={sessionControls}
            onNavigateTab={handleNavigateTab}
          />
        </Suspense>
      ) : (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý tài khoản...</div>}>
          <UsersComponent
            gateway={userGateway}
            roleGateway={roleGateway}
            permissions={permissions}
            visibleNavItems={visibleItems}
            sessionControls={sessionControls}
            onNavigateTab={handleNavigateTab}
          />
        </Suspense>
      )}
    </div> : <div className="auth-shell__layout" inert={modalOpen} aria-hidden={modalOpen}>
      <BrandPanel/>
      {session === null ? <LoginForm gateway={gateway} onSession={value => { setNotice(''); setLogoutError(''); setConfirmingLogout(false); setWork(undefined); setCurrentTab('approvals'); setSession(value); }} notice={notice}/>
        : <main className="auth-main"/>}
    </div>}
    {session && (session.kind === 'restricted' || changing) &&
      <ChangePassword gateway={gateway} forced={session.kind === 'restricted'} logoutError={logoutError} suspended={confirmingLogout}
        onComplete={() => { setChanging(false); setSession(null); setNotice('Đổi mật khẩu thành công.'); }}
        onLogout={() => setConfirmingLogout(true)} onClose={() => { setChanging(false); setLogoutError(''); }}/>}
    {session && confirmingLogout && <ConfirmLogout busy={loggingOut} onCancel={() => setConfirmingLogout(false)} onConfirm={logout}/>}
  </div>;
}
