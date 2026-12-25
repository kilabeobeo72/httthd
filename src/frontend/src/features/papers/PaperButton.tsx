import { useState } from 'react';
import './paper.css';

export type PaperRow = [label: string, value?: string | null, field?: string];
export type Paper = {
  title: string;
  code?: string;
  status?: string;
  sections: { heading?: string; rows: PaperRow[]; newPage?: boolean }[];
  table?: { labels: string[]; widths: number[]; rows: string[][] };
  totals?: PaperRow[];
  signatures: [string, string];
};

export function downloadPaper(file: File) {
  const link = document.createElement('a');
  link.href = URL.createObjectURL(file);
  link.download = file.name;
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 60000);
}

export function PaperButton({ paper, label = 'Tải PDF' }: { paper: () => Paper; label?: string }) {
  const [working, setWorking] = useState(false);
  const [failed, setFailed] = useState(false);
  async function download() {
    setWorking(true);
    setFailed(false);
    try {
      const { renderPaper } = await import('./renderPaper');
      downloadPaper(await renderPaper(paper()));
    } catch {
      setFailed(true);
    } finally {
      setWorking(false);
    }
  }
  return <>
    <button className="paper-download" type="button" disabled={working}
      onClick={() => void download()}>{working ? 'Đang tạo…' : label}</button>
    {failed && <span role="alert">Không thể tạo bản in.</span>}
  </>;
}
