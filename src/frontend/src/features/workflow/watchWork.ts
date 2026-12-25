export function watchWork<T>(
  load: () => Promise<T>,
  onData: (value: T) => void,
  onError: (cause: unknown) => void,
) {
  let stopped = false;
  let busy = false;
  let timer: number | undefined;

  async function refresh() {
    if (stopped || busy || document.hidden) return;
    window.clearTimeout(timer);
    busy = true;
    try {
      const result = await load();
      if (!stopped) onData(result);
    } catch (cause) {
      if (!stopped) onError(cause);
    } finally {
      busy = false;
      if (!stopped) timer = window.setTimeout(refresh, 30_000);
    }
  }

  void refresh();
  window.addEventListener('focus', refresh);
  document.addEventListener('visibilitychange', refresh);
  return () => {
    stopped = true;
    window.clearTimeout(timer);
    window.removeEventListener('focus', refresh);
    document.removeEventListener('visibilitychange', refresh);
  };
}
