# Marketing assets

- `keyart/` — Asset Store images rendered at exact pixel sizes.
- `keyart-template.html` — the design. Edit this, not the PNGs.
- `render-keyart.js` — re-renders every size with headless Chromium.

```bash
node render-keyart.js
```

Verify the portal's currently required sizes before submitting; Unity changes them.
Add or adjust entries in the `SIZES` array in `render-keyart.js` as needed.
