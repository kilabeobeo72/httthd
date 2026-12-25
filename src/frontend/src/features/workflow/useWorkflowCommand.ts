import { errorText } from '../userError';
import { useRef, useState } from 'react';
import { WorkflowApiError } from './workflowGateway';

/** A lost response keeps the command identity until the same request succeeds or is definitively rejected. */
export function useWorkflowCommand() {
  const pending = useRef<{ signature: string; key: string } | null>(null);
  const running = useRef(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function execute<T>(
    signature: string,
    action: (key: string) => Promise<T>
  ): Promise<T | undefined> {
    if (running.current) return;
    running.current = true;
    setBusy(true);
    setError('');
    if (pending.current?.signature !== signature)
      pending.current = { signature, key: crypto.randomUUID() };
    try {
      const result = await action(pending.current.key);
      pending.current = null;
      return result;
    } catch (cause) {
      if (cause instanceof WorkflowApiError && cause.status >= 400 && cause.status < 500)
        pending.current = null;
      setError(errorText(cause, 'Không thể xử lý yêu cầu.'));
    } finally {
      running.current = false;
      setBusy(false);
    }
  }
  return { execute, busy, error, setError };
}
