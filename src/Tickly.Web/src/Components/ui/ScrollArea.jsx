import { forwardRef, useCallback, useEffect, useImperativeHandle, useRef } from 'react';

const EDGE = 2; // px of slack, so sub-pixel scroll positions don't make the fades flicker

// The app's scroll container: native scrolling (wheel, touch, keyboard) with the themed scrollbar from
// Styles/scrollbar.scss and a soft fade on any edge that still has content behind it.
// Give it a height (maxHeight, or CSS such as flex: 1 + min-height: 0) and it scrolls when the content is taller.
// `className` styles the scroller, `contentClassName` the wrapper around the children (padding, flex gap...).
// The page itself needs no wrapper: the same scrollbar styling applies to it globally.
const ScrollArea = forwardRef(function ScrollArea(
  { className = '', contentClassName = '', maxHeight, fade = true, style, onScroll, children, ...rest },
  ref,
) {
  const scroller = useRef(null);
  const content = useRef(null);
  useImperativeHandle(ref, () => scroller.current);

  // Plain attributes instead of state: scrolling never re-renders anything.
  const measure = useCallback(() => {
    const el = scroller.current;
    if (!el) return;
    el.toggleAttribute('data-top', el.scrollTop > EDGE);
    el.toggleAttribute('data-bottom', el.scrollHeight - el.clientHeight - el.scrollTop > EDGE);
  }, []);

  // Content that grows or shrinks (a form that shows an error, a list that loads) changes both answers.
  useEffect(() => {
    if (!fade) return undefined;
    const observer = new ResizeObserver(measure);
    observer.observe(scroller.current);
    observer.observe(content.current);
    return () => observer.disconnect();
  }, [fade, measure]);

  return (
    <div
      ref={scroller}
      className={`scroll-area${fade ? ' is-fading' : ''}${className ? ` ${className}` : ''}`}
      style={maxHeight ? { ...style, maxHeight } : style}
      onScroll={(e) => { if (fade) measure(); onScroll?.(e); }}
      {...rest}
    >
      <div ref={content} className={`scroll-area-content${contentClassName ? ` ${contentClassName}` : ''}`}>
        {children}
      </div>
    </div>
  );
});

export default ScrollArea;
