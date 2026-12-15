import { snapdom } from '../npm/snapdom@2.0.1/dist/snapdom.min.js';

export async function getScreenshotStream(selector, proxyUrl, scale = 1) {
    const el = document.querySelector(selector);
    if (!el) {
        return null;
    }

    const out = await snapdom(el, {
        type: 'png',
        scale: scale,
        useProxy: proxyUrl || 'https://api.allorigins.win/raw?url=',
        /*plugins: [{
            name: 'screenshot-plugin',
            async afterClone(context) {
                console.log(context.clone);
            },
        }]*/
    });
    const blob = await out.toBlob(null);
    const arrayBuffer = await blob.arrayBuffer();
    return new Uint8Array(arrayBuffer);
}

// 分享卡片预览：固定比例画布时自适应缩放预览，并让正文在画布内自动收缩字号
export function prepareShareCard(cardSelector, stageSelector, retry = 0) {
    const card = document.querySelector(cardSelector);
    const stage = document.querySelector(stageSelector);
    if (!card || !stage) {
        return;
    }

    const scaler = card.parentElement;
    if (!scaler) {
        return;
    }

    if (!card.classList.contains('sic--fixed-size')) {
        scaler.style.transform = 'scale(1)';
        stage.style.width = '';
        stage.style.height = '';
        return;
    }

    // 1) 正文自动收缩：从 15px 逐步缩小，直到内容不再溢出正文区（最低 55%）
    const content = card.querySelector('.sic-content');
    if (content) {
        card.style.setProperty('--sic-fit', '1');
        let fit = 1;
        for (let i = 0; i < 24 && content.scrollHeight > content.clientHeight + 1 && fit > 0.55; i++) {
            fit = Math.max(0.55, fit - 0.03);
            card.style.setProperty('--sic-fit', String(fit));
        }
    }

    // 2) 预览自适应缩放：卡片保持设计尺寸（导出清晰），预览区按可用宽高等比缩小
    const host = stage.parentElement;
    if (!host) {
        return;
    }

    const hostStyle = getComputedStyle(host);
    const padX = (parseFloat(hostStyle.paddingLeft) || 0) + (parseFloat(hostStyle.paddingRight) || 0);
    const padY = (parseFloat(hostStyle.paddingTop) || 0) + (parseFloat(hostStyle.paddingBottom) || 0);
    const availW = host.clientWidth - padX;
    const availH = host.clientHeight - padY;
    const w = card.offsetWidth;
    const h = card.offsetHeight;

    if (!w || !h || availW <= 0 || availH <= 0) {
        if (retry < 3) {
            setTimeout(() => prepareShareCard(cardSelector, stageSelector, retry + 1), 120);
        }
        return;
    }

    const k = Math.min(1, availW / w, availH / h);
    scaler.style.transform = `scale(${k})`;
    stage.style.width = `${w * k}px`;
    stage.style.height = `${h * k}px`;

    // 图片等异步内容加载后高度可能变化：延迟再校正一次
    if (retry === 0) {
        setTimeout(() => {
            const c = document.querySelector(cardSelector);
            if (c && c.classList.contains('sic--fixed-size')) {
                const contentEl = c.querySelector('.sic-content');
                if (contentEl && contentEl.scrollHeight > contentEl.clientHeight + 1) {
                    prepareShareCard(cardSelector, stageSelector, 1);
                } else if (contentEl) {
                    // 内容可能因图片加载撑高，重新测量并缩放
                    const s = c.parentElement;
                    const st = document.querySelector(stageSelector);
                    if (s && st && st.parentElement) {
                        const hs = getComputedStyle(st.parentElement);
                        const px = (parseFloat(hs.paddingLeft) || 0) + (parseFloat(hs.paddingRight) || 0);
                        const py = (parseFloat(hs.paddingTop) || 0) + (parseFloat(hs.paddingBottom) || 0);
                        const aw = st.parentElement.clientWidth - px;
                        const ah = st.parentElement.clientHeight - py;
                        const cw = c.offsetWidth;
                        const ch = c.offsetHeight;
                        if (cw && ch && aw > 0 && ah > 0) {
                            const kk = Math.min(1, aw / cw, ah / ch);
                            s.style.transform = `scale(${kk})`;
                            st.style.width = `${cw * kk}px`;
                            st.style.height = `${ch * kk}px`;
                        }
                    }
                }
            }
        }, 320);
    }
}
