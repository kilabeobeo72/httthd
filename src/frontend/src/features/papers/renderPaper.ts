import { PDFDocument, PDFName, rgb, type PDFPage } from 'pdf-lib';
import fontkit from '@pdf-lib/fontkit';
import regularUrl from 'dejavu-fonts-ttf/ttf/DejaVuSans.ttf?url';
import boldUrl from 'dejavu-fonts-ttf/ttf/DejaVuSans-Bold.ttf?url';
import type { Paper } from './PaperButton';

const ink = rgb(.08, .17, .26);
const muted = rgb(.27, .35, .43);
const teal = rgb(.02, .37, .36);
const pale = rgb(.93, .97, .97);

export async function renderPaper(paper: Paper, editable = true) {
  const doc = await PDFDocument.create();
  doc.setTitle(paper.title + (paper.code ? ' ' + paper.code : ''));
  doc.setLanguage('vi-VN');
  doc.registerFontkit(fontkit);
  const load = async (url: string, subset: boolean) =>
    doc.embedFont(await (await fetch(url)).arrayBuffer(), { subset });
  const [regular, bold] = await Promise.all([load(regularUrl, !editable), load(boldUrl, true)]);
  const form = doc.getForm();
  form.acroForm.dict.set(PDFName.of('DR'), doc.context.obj({ Font: { [regular.name]: regular.ref } }));
  let page: PDFPage;
  let y = 0;
  function text(value: string, x: number, baseline: number, size = 10, strong = false, color = ink) {
    page.drawText(value.normalize('NFC'), { x, y: baseline, size, font: strong ? bold : regular, color });
  }
  function nextPage() {
    page = doc.addPage([595, 842]);
    text(paper.status || 'Hồ sơ nghiệp vụ', 46, 790, 10, true, teal);
    if (paper.code) text('Số ' + paper.code, 315, 790, 10, true);
    page.drawRectangle({ x: 46, y: 778, width: 503, height: 1.5, color: teal });
    y = 748;
  }
  function space(height: number) {
    if (y - height < 60) nextPage();
  }
  function heading(title: string) {
    space(68);
    text(title, 46, y, 13, true, teal);
    y -= 30;
  }
  function wrap(value: string, width: number, size = 10) {
    const lines: string[] = [];
    for (const paragraph of value.normalize('NFC').split(/\r?\n/)) {
      let line = '';
      for (const word of paragraph.trim().split(/\s+/)) {
        const joined = line ? line + ' ' + word : word;
        if (regular.widthOfTextAtSize(joined, size) <= width) {
          line = joined;
          continue;
        }
        if (line) lines.push(line);
        line = '';
        for (const char of word) {
          if (regular.widthOfTextAtSize(line + char, size) > width) {
            lines.push(line);
            line = '';
          }
          line += char;
        }
      }
      lines.push(line);
    }
    return lines;
  }
  function row(label: string, value?: string | null, field?: string) {
    const lines = wrap(value?.trim() || '', 350);
    space(Math.min(lines.length * 16 + 12, 100));
    text(label, 46, y, 10, false, muted);
    if (!value?.trim() && field && editable) {
      const input = form.createTextField(field);
      input.addToPage(page, { x: 190, y: y - 6, width: 359, height: 21, font: regular,
        backgroundColor: pale, textColor: ink, borderWidth: 0 });
      input.setFontSize(10);
    } else if (!value?.trim()) {
      page.drawLine({ start: { x: 190, y: y - 3 }, end: { x: 549, y: y - 3 }, thickness: .5, color: muted });
    }
    for (const line of lines) {
      space(16);
      text(line, 194, y);
      y -= 16;
    }
    y -= 12;
  }
  nextPage();
  text(paper.title, 46, y - 10, 20, true);
  y -= 54;
  for (const section of paper.sections) {
    if (section.newPage) nextPage();
    if (section.heading) heading(section.heading);
    for (const entry of section.rows) row(...entry);
    y -= 12;
  }
  const table = paper.table;
  if (table) {
    function cells(values: string[], header: boolean, keepWithSignatures = false) {
      const wrapped = values.map((v, i) => wrap(v, table!.widths[i] - 8, 8));
      const height = Math.max(...wrapped.map(lines => lines.length)) * 12 + 10;
      if (!header && y - height < (keepWithSignatures ? 245 : 62)) {
        nextPage();
        cells(table!.labels, true);
      }
      let x = 46;
      if (header) page.drawRectangle({ x, y: y - height + 11, width: 503, height, color: pale });
      wrapped.forEach((lines, i) => {
        lines.forEach((line, j) => text(line, x + 4, y - j * 12 - 3, 8, false, header ? teal : ink));
        x += table!.widths[i];
      });
      y -= height;
      page.drawLine({ start: { x: 46, y: y + 11 }, end: { x: 549, y: y + 11 }, thickness: .6, color: pale });
    }
    space(65);
    cells(table.labels, true);
    table.rows.forEach((items, index) => {
      cells(items, false, !paper.totals && index === table.rows.length - 1);
    });
    y -= 20;
  }
  if (paper.totals) {
    space(165 + paper.totals.length * 28);
    for (const entry of paper.totals) row(...entry);
  }
  space(165);
  for (const [index, title] of paper.signatures.entries()) {
    const center = 166 + index * 263;
    text(title, center - bold.widthOfTextAtSize(title, 11) / 2, y - 20, 11, true);
    text('Ký, ghi rõ họ tên', center - 38, y - 41, 9, false, muted);
  }
  doc.getPages().forEach((sheet, i) => {
    page = sheet;
    text(paper.title, 46, 36, 9, false, muted);
    text('Trang ' + (i + 1) + ' / ' + doc.getPageCount(), 467, 36, 9, false, muted);
  });
  form.updateFieldAppearances(regular);
  const bytes = await doc.save({ updateFieldAppearances: false });
  return new File([new Uint8Array(bytes)], (paper.code || paper.title) + '.pdf', { type: 'application/pdf' });
}
