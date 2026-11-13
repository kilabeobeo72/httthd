import { lazy, Suspense, useEffect, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { BrandPanel } from './BrandPanel';
import { ChangePassword } from './ChangePassword';
import { ConfirmLogout } from './ConfirmLogout';
import { LoginForm } from './LoginForm';
import type { AuthGateway, Session } from './authGateway';
import type { UserGateway } from '../users/userGateway';
import type { RoleGateway } from '../roles/roleGateway';

const DemoUsers = import.meta.env.DEV
  ? lazy(async () => ({ default: (await import('../users-preview/UserManagementPreview')).UserManagementPreview }))
  : null;
const RealUsers = lazy(async () => ({ default: (await import('../users/UserManagement')).UserManagement }));
const RealRoles = lazy(async () => ({ default: (await import('../roles/RoleManagement')).RoleManagement }));

export function AuthApp({
  gateway,
  userGateway,
  roleGateway,
}: {
  gateway: AuthGateway;
  userGateway?: UserGateway;
  roleGateway?: RoleGateway;
}) {
  const [session, setSession] = useState<Session | null | undefined>(undefined);
  const [notice, setNotice] = useState('');
  const [changing, setChanging] = useState(false);
  const [logoutError, setLogoutError] = useState('');
  const [confirmingLogout, setConfirmingLogout] = useState(false);
  const [loggingOut, setLoggingOut] = useState(false);
  const [currentTab, setCurrentTab] = useState<'users' | 'roles'>('users');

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
          setNotice('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.');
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
      setNotice('Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.');
    };
    window.addEventListener('auth:expired', expired);
    return () => window.removeEventListener('auth:expired', expired);
  }, []);

  async function logout() {
    setLogoutError('');
    setLoggingOut(true);
    try { await gateway.logout(); setSession(null); setChanging(false); setNotice('Đã đăng xuất.'); }
    catch (cause) { setLogoutError(cause instanceof Error ? cause.message : 'Không thể đăng xuất. Vui lòng thử lại.'); }
    finally { setLoggingOut(false); setConfirmingLogout(false); }
  }

  if (session === undefined) return <div className="app-loading" role="status">Đang kiểm tra phiên làm việc...</div>;
  const modalOpen = !!session && (session.kind === 'restricted' || changing || confirmingLogout);
  const UsersComponent = userGateway ? RealUsers : (DemoUsers ?? RealUsers);
  const permissions = session?.permissions ?? [];
  const canViewUsers = permissions.includes('USER_VIEW');
  const canViewRoles = permissions.includes('ROLE_VIEW');
  const visibleItems = [canViewUsers && 'users', canViewRoles && 'roles'].filter((item): item is string => Boolean(item));
  const activeTab = currentTab === 'roles' && canViewRoles || !canViewUsers && canViewRoles ? 'roles' : 'users';

  return <div className={session?.kind === 'normal' ? 'demo-app' : 'auth-shell'}>
    {session?.kind === 'normal' ? <div inert={modalOpen} aria-hidden={modalOpen}>
      {!canViewUsers && !canViewRoles ? <main className="app-loading">
        <p>Bạn chưa có quyền sử dụng chức năng quản trị hệ thống.</p>
        <button type="button" onClick={() => setChanging(true)}>Đổi mật khẩu</button>
        <button type="button" onClick={() => setConfirmingLogout(true)}>Đăng xuất</button>
      </main> : activeTab === 'roles' ? (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý vai trò...</div>}>
          <RealRoles
            gateway={roleGateway}
            grantedPermissions={permissions}
            visibleNavItems={visibleItems}
            sessionControls={{
              displayName: session.displayName,
              onChangePassword: () => { setLogoutError(''); setChanging(true); },
              onLogout: () => setConfirmingLogout(true),
              logoutError,
            }}
            onNavigateTab={(tab) => {
              if (tab === 'users') setCurrentTab('users');
            }}
          />
        </Suspense>
      ) : (
        <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý tài khoản...</div>}>
          <UsersComponent
            gateway={userGateway}
            roleGateway={roleGateway}
            permissions={permissions}
            visibleNavItems={visibleItems}
            sessionControls={{
              displayName: session.displayName,
              onChangePassword: () => { setLogoutError(''); setChanging(true); },
              onLogout: () => setConfirmingLogout(true),
              logoutError,
            }}
            onNavigateTab={(tab) => {
              if (tab === 'roles') setCurrentTab('roles');
            }}
          />
        </Suspense>
      )}
    </div> : <div className="auth-shell__layout" inert={modalOpen} aria-hidden={modalOpen}>
      <BrandPanel/>
      {session === null ? <LoginForm gateway={gateway} onSession={value => { setNotice(''); setLogoutError(''); setConfirmingLogout(false); setSession(value); }} notice={notice}/>
        : <main className="auth-main"/>}
    </div>}
    {session && (session.kind === 'restricted' || changing) &&
      <ChangePassword gateway={gateway} forced={session.kind === 'restricted'} logoutError={logoutError} suspended={confirmingLogout}
        onComplete={() => { setChanging(false); setSession(null); setNotice('Đổi mật khẩu thành công. Vui lòng đăng nhập lại.'); }}
        onLogout={() => setConfirmingLogout(true)} onClose={() => { setChanging(false); setLogoutError(''); }}/>}
    {session && confirmingLogout && <ConfirmLogout busy={loggingOut} onCancel={() => setConfirmingLogout(false)} onConfirm={logout}/>}
  </div>;
}
