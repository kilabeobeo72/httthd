import { useLayoutEffect, useRef } from 'react';
import './stepBar.css';

export type PageStep = { title: string; note?: string; completed?: boolean; active?: boolean; disabled?: boolean };

type Props = {
  steps: PageStep[];
  sections?: boolean;
  current: number;
  onChange: (index: number) => void;
  disabled?: boolean;
  label?: string;
};

export function StepBar({ sections, steps, current, onChange, disabled, label = 'Các bước' }: Props) {
  const bar = useRef<HTMLDivElement>(null);
  const previous = useRef(current);
  useLayoutEffect(() => {
    const button = bar.current?.querySelector<HTMLButtonElement>('[aria-current="step"]');
    if (!button || !bar.current) return;
    const strip = bar.current;
    const centerCurrent = () => {
      if (strip.clientWidth) {
        strip.scrollLeft = button.offsetLeft - (strip.clientWidth - button.offsetWidth) / 2;
      }
    };
    centerCurrent();
    if (previous.current !== current) {
      button.focus({ preventScroll: true });
      // A sticky bar stays visible even if the beginning of its panel has scrolled away.
      const root = strip.parentElement;
      if (root && root.getBoundingClientRect().top <= 1) {
        root.parentElement?.scrollIntoView?.({ block: 'start' });
      } else {
        root?.scrollIntoView?.({ block: 'nearest' });
      }
      previous.current = current;
    }
    // A nested approval bar can first render inside a hidden page.
    if (typeof ResizeObserver !== 'undefined') {
      const observer = new ResizeObserver(centerCurrent);
      observer.observe(strip);
      return () => observer.disconnect();
    }
  }, [current, steps.length]);

  return (
    <div className={sections ? 'step-bar step-bar--sections' : 'step-bar'} role="group" aria-label={label}>
      <div className="step-bar__strip" ref={bar}>
        {steps.map(({ title, note, completed, active, disabled: locked }, index) => (
          <button key={index} type="button" className="step-bar__item"
            disabled={disabled || locked} onClick={() => onChange(index)}
            aria-label={title} aria-description={completed ? 'Đã hoàn tất' : note}
            data-completed={completed || undefined} data-active={active || undefined}
            aria-current={index === current ? 'step' : undefined}>
            {!sections && <span className="step-bar__number" aria-hidden="true">{completed ? '✓' : index + 1}</span>}
            <span><strong>{title}</strong>{note && <small>{note}</small>}</span>
          </button>
        ))}
      </div>
    </div>
  );
}
