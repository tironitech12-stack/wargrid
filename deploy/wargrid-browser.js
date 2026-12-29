(() => {
    const canvas = document.querySelector('#unity-canvas');
    const style = document.createElement('style');
    style.textContent = `
        body { background: #10171d; color: white; overflow: hidden }
        .unity-desktop #unity-fullscreen-container:not(:fullscreen) {
            width: min(100vw, calc((100dvh - 42px) * 16 / 9)) !important;
            height: auto !important;
            aspect-ratio: 16 / 9;
        }
        #unity-fullscreen-container:fullscreen { width: 100% !important; height: 100% !important }
    `;
    document.head.append(style);
    // Embedded browsers may reject pointer lock even with a user gesture.
    if (!canvas.requestPointerLock) return;
    const lock = canvas.requestPointerLock.bind(canvas);
    const hint = document.createElement('div');
    hint.style.cssText = 'position:absolute;bottom:12%;width:100%;text-align:center;background:#07121ddd;color:white;font:14px sans-serif;padding:8px 0;pointer-events:none';
    hint.textContent = 'Clique no jogo para capturar o mouse. Se o bloqueio persistir, abra no Chrome ou Edge.';
    hint.hidden = true;
    canvas.parentElement.append(hint);
    document.addEventListener('pointerlockchange', () => { hint.hidden = true; });
    canvas.requestPointerLock = async (...args) => {
        try { await lock(...args); }
        catch (error) {
            if (!['WrongDocumentError','NotAllowedError','SecurityError'].includes(error.name)) throw error;
            hint.hidden = false;
            setTimeout(() => { hint.hidden = true; }, 6000);
        }
    };
    canvas.addEventListener('click', () => {
        if (!hint.hidden && !document.pointerLockElement) canvas.requestPointerLock();
    });
})();
