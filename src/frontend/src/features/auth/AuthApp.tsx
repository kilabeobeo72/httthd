import { lazy, Suspense, useEffect, useState } from 'react';
import { Icon } from '../../shared/ui/Icon';
import { BrandPanel } from './BrandPanel';
import { ChangePassword } from './ChangePassword';
import { ConfirmLogout } from './ConfirmLogout';
import { LoginForm } from './LoginForm';
import type { AuthGateway, Session } from './authGateway';

const DemoUsers = import.meta.env.DEV
  ? lazy(async () => ({ default: (await import('../users-preview/UserManagementPreview')).UserManagementPreview }))
  : null;

export function AuthApp({ gateway }: { gateway: AuthGateway }) {
  const [session, setSession] = useState<Session | null | undefined>(undefined);
  const [notice, setNotice] = useState('');
  const [changing, setChanging] = useState(false);
  const [logoutError, setLogoutError] = useState('');
  const [confirmingLogout, setConfirmingLogout] = useState(false);
  const [loggingOut, setLoggingOut] = useState(false);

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
        } else if (value.kind !== session.kind || value.displayName !== session.displayName) {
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
  return <div className={session?.kind === 'normal' && DemoUsers ? 'demo-app' : 'auth-shell'}>
    {session?.kind === 'normal' && DemoUsers ? <div inert={modalOpen} aria-hidden={modalOpen}>
      <Suspense fallback={<div className="app-loading" role="status">Đang mở màn quản lý tài khoản...</div>}>
        <DemoUsers sessionControls={{ displayName: session.displayName,
          onChangePassword: () => { setLogoutError(''); setChanging(true); },
          onLogout: () => setConfirmingLogout(true), logoutError }}/>
      </Suspense>
    </div> : <div className="auth-shell__layout" inert={modalOpen} aria-hidden={modalOpen}>
      <BrandPanel/>
      {session === null ? <LoginForm gateway={gateway} onSession={value => { setNotice(''); setLogoutError(''); setConfirmingLogout(false); setSession(value); }} notice={notice}/>
        : session.kind === 'normal' ? <main className="auth-main"><div className="welcome-card">
          <span className="section-mark"><Icon name="shield" size={23}/></span>
          <h2>Xin chào, {session.displayName}</h2><p className="intro">Bạn đã đăng nhập vào hệ thống ABC Logistics.</p>
          {logoutError && !changing && !confirmingLogout && <div className="notice notice--error" role="alert">{logoutError}</div>}
          <div className="welcome-actions"><button className="button button--primary" onClick={() => setChanging(true)}>Đổi mật khẩu</button><button className="button button--secondary" onClick={() => setConfirmingLogout(true)}>Đăng xuất</button></div>
        </div></main> : <main className="auth-main"/>}
    </div>}
    {session && (session.kind === 'restricted' || changing) &&
      <ChangePassword gateway={gateway} forced={session.kind === 'restricted'} logoutError={logoutError} suspended={confirmingLogout}
        onComplete={() => { setChanging(false); setSession(null); setNotice('Đổi mật khẩu thành công. Vui lòng đăng nhập lại.'); }}
        onLogout={() => setConfirmingLogout(true)} onClose={() => { setChanging(false); setLogoutError(''); }}/>}
    {session && confirmingLogout && <ConfirmLogout busy={loggingOut} onCancel={() => setConfirmingLogout(false)} onConfirm={logout}/>}
  </div>;
}
