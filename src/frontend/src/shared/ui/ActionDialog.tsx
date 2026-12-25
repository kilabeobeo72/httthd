import { useLayoutEffect, useRef, useState, type ReactNode } from 'react';
import './ActionDialog.css';

export function ActionDialog({ title, children, onClose, busy, compact, ownHeading }: {
  title: string; children: ReactNode; onClose: () => void;
  busy?: boolean; compact?: boolean; ownHeading?: boolean;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useLayoutEffect(() => {
    const dialog = ref.current!;
    if (dialog.showModal) dialog.showModal();
    else dialog.open = true;
    return () => dialog.close?.();
  }, []);
  return <dialog ref={ref} aria-label={title} className={'action-dialog' + (compact ? ' action-dialog--small' : '')}
    onCancel={event => {
      event.preventDefault();
      if (!busy && !event.currentTarget.querySelector('[aria-busy="true"]')) onClose();
    }}>
    {!ownHeading && <h2>{title}</h2>}
    {children}
  </dialog>;
}

export function ConfirmAction({ label, subject, disabled, className, onConfirm }: {
  label: string; subject: string; disabled?: boolean; className?: string;
  onConfirm: () => Promise<unknown>;
}) {
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  async function confirm() {
    if (busy || disabled) return;
    setBusy(true);
    try { await onConfirm(); }
    finally { setOpen(false); setBusy(false); }
  }
  return <>
    <button type="button" aria-haspopup="dialog" className={className} disabled={disabled || busy}
      onClick={() => setOpen(true)}>{label}</button>
    {open && <ActionDialog title={label} compact busy={busy} onClose={() => setOpen(false)}>
      <p>{subject}</p>
      <div className="wf-actions">
        <button type="button" disabled={busy} onClick={() => setOpen(false)}>Hủy</button>
        <button type="button" className="wf-primary" disabled={disabled || busy} onClick={confirm}>{label}</button>
      </div>
    </ActionDialog>}
  </>;
}
