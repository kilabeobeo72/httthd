import { useEffect, useEffectEvent, useState } from 'react';
import { createPortal } from 'react-dom';
import { Icon } from './Icon';
import './notification.css';

export function Notification({ message, type = 'success', onClose }: {
  message: string;
  type?: 'success' | 'error';
  onClose: () => void;
}) {
  const [host, setHost] = useState<HTMLElement | null>(null);
  const [paused, setPaused] = useState(false);
  const dismiss = useEffectEvent(onClose);

  useEffect(() => {
    let layer = document.getElementById('app-notifications');
    if (!layer) {
      layer = document.createElement('div');
      layer.id = 'app-notifications';
      document.body.appendChild(layer);
    }
    setHost(layer);
    return () => { if (!layer.childElementCount) layer.remove(); };
  }, []);

  useEffect(() => {
    if (paused || type === 'error') return;
    const timer = window.setTimeout(() => dismiss(), 5000);
    return () => window.clearTimeout(timer);
  }, [message, type, paused]);

  return host && createPortal(
    <div role={type === 'error' ? 'alert' : 'status'} className={'app-notification ' + type}
      onMouseEnter={() => setPaused(true)} onMouseLeave={() => setPaused(false)}
      onFocus={() => setPaused(true)} onBlur={() => setPaused(false)}>
      <Icon name={type === 'error' ? 'triangleAlert' : 'check'} size={19} />
      <span>{message}</span>
      <button type="button" aria-label="Đóng thông báo" onClick={onClose}><Icon name="close" size={16} /></button>
    </div>, host);
}
