// Tiptap editor bridge for Blazor. Loaded as an ES module; lazy-imports Tiptap
// from esm.sh so the project doesn't need a frontend build pipeline.
//
// Toolbar buttons are wired in JS (not Blazor) so the editor never loses its
// selection through a SignalR roundtrip. Each button declares its action via
// data-tiptap-action (+ optional data-tiptap-level).

const moduleReady = (async () => {
    const { Editor } = await import('https://esm.sh/@tiptap/core@2');
    const StarterKit = (await import('https://esm.sh/@tiptap/starter-kit@2')).default;

    const editors = new Map();

    function wireToolbar(wrapper, editor) {
        if (!wrapper) return;
        wrapper.querySelectorAll('[data-tiptap-action]').forEach(btn => {
            btn.addEventListener('mousedown', e => e.preventDefault());
            btn.addEventListener('click', () => {
                const action = btn.dataset.tiptapAction;
                const levelAttr = btn.dataset.tiptapLevel;
                try {
                    let chain = editor.chain().focus();
                    if (levelAttr) {
                        chain[action]({ level: parseInt(levelAttr, 10) }).run();
                    } else {
                        chain[action]().run();
                    }
                } catch (err) {
                    console.error('[tiptap] command error', action, err);
                }
            });
        });
    }

    return {
        init(editorId, wrapperId, initialContent) {
            const el = document.getElementById(editorId);
            if (!el) return;
            if (editors.has(editorId)) editors.get(editorId).destroy();

            const editor = new Editor({
                element: el,
                extensions: [
                    StarterKit.configure({
                        heading: { levels: [1, 2, 3] },
                    }),
                ],
                content: initialContent || '',
                editorProps: {
                    attributes: {
                        class: 'tiptap-content focus:outline-none min-h-[180px] px-3 py-2'
                    }
                },
            });
            editors.set(editorId, editor);
            wireToolbar(document.getElementById(wrapperId), editor);
        },
        getHTML(id) {
            const ed = editors.get(id);
            if (!ed) return '';
            return ed.isEmpty ? '' : ed.getHTML();
        },
        setHTML(id, html) { editors.get(id)?.commands.setContent(html || ''); },
        destroy(id) { editors.get(id)?.destroy(); editors.delete(id); },
    };
})();

window.tiptap = {
    init: async (editorId, wrapperId, content) => (await moduleReady).init(editorId, wrapperId, content),
    getHTML: async (id) => (await moduleReady).getHTML(id),
    setHTML: async (id, html) => (await moduleReady).setHTML(id, html),
    destroy: async (id) => (await moduleReady).destroy(id),
};
