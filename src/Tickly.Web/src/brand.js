// Browser tab title + icon. Works even if index.html still has the default head.
const ICON = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
<defs><linearGradient id="g" x1="0" y1="1" x2="1" y2="0">
<stop offset="0" stop-color="#6fdc9b"/><stop offset=".55" stop-color="#ffc266"/><stop offset="1" stop-color="#ff7a7a"/>
</linearGradient></defs>
<rect width="64" height="64" rx="16" fill="#0b0d10"/>
<path d="M17 33.5 27.5 44 47 20" fill="none" stroke="url(#g)" stroke-width="7.5" stroke-linecap="round" stroke-linejoin="round"/>
</svg>`;

export function applyBrand() {
  document.title = 'Tickly';
  let link = document.querySelector("link[rel~='icon']");
  if (!link) { link = document.createElement('link'); link.rel = 'icon'; document.head.appendChild(link); }
  link.type = 'image/svg+xml';
  link.href = `data:image/svg+xml,${encodeURIComponent(ICON)}`;
}
