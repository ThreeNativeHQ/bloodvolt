// The game keeps its keys, as WebGLInput.captureAllKeyboardInput of Unity: Tab, Space, the arrows, Backspace, quick find
// and F1 do not leave or scroll the page. The browser keeps its shortcuts, and a field of the page keeps its keys.
addEventListener('keydown', event => {
  if (event.ctrlKey || event.metaKey || ['F5', 'F11', 'F12'].includes(event.key)) return
  if (event.target.isContentEditable || event.target.closest?.('input, textarea, select')) return
  event.preventDefault()
})
