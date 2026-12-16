import { snapdom } from '../npm/snapdom@2.0.1/dist/snapdom.min.js';

// 等浏览器完成一帧布局。切换画布尺寸后 aspect-ratio / flex 高度需要一到两帧才稳定，
// 立刻读 clientHeight 会拿到旧值（甚至 0），导致图片高度上限算错、不随尺寸变化。
function nextFrame() {
    return new Promise(resolve =>
        requestAnimationFrame(() => requestAnimationFrame(resolve))
    );
}

// 等待卡片内所有图片加载完成（失败/超时也算结束），返回图片总数
// 图片是异步加载的：不等就测量会按"图还没加载"的高度算，导致预览与导出布局错位
function waitForImages(card, timeoutMs = 4000) {
    const imgs = Array.from(card.querySelectorAll('img'));
    if (!imgs.length) {
        return Promise.resolve(0);
    }

    // 懒加载的图片不在视口内不会自动加载，这里强制改为立即加载
    imgs.forEach(img => {
        if (img.loading === 'lazy') {
            img.loading = 'eager';
        }
    });

    // complete 为 true 表示已结束（成功或失败），不必再等
    const pending = imgs.filter(img => !img.complete);
    if (!pending.length) {
        return Promise.resolve(imgs.length);
    }

    return new Promise(resolve => {
        let settled = 0;
        const done = () => {
            settled++;
            if (settled >= pending.length) {
                resolve(imgs.length);
            }
        };

        pending.forEach(img => {
            img.addEventListener('load', done, { once: true });
            img.addEventListener('error', done, { once: true });
        });

        // 兜底：个别图片卡住也不能无限等
        setTimeout(() => resolve(imgs.length), timeoutMs);
    });
}

// 固定比例画布：正文区高度被画布锁死，需要让字号与图片高度一起收缩到不溢出
function fitContent(card) {
    const content = card.querySelector('.sic-content');
    if (!content) {
        return;
    }

    card.style.setProperty('--sic-fit', '1');

    // 图片高度上限按正文区可用高度动态设定（单图最多占 62%，给文字留位置）。
    // 写死像素值在不同画布比例下会过大（被裁）或过小（图片被压得很小）
    const availH = content.clientHeight;
    if (availH > 0) {
        const imgMax = Math.max(96, Math.floor(availH * 0.62));
        card.style.setProperty('--sic-img-max', `${imgMax}px`);
    }

    let fit = 1;
    for (let i = 0; i < 24 && content.scrollHeight > content.clientHeight + 1 && fit > 0.55; i++) {
        fit = Math.max(0.55, fit - 0.03);
        card.style.setProperty('--sic-fit', String(fit));
    }
}

// 预览自适应缩放：卡片保持设计尺寸（导出清晰），预览区按可用宽高等比缩小
function fitPreview(card, stage, scaler) {
    const host = stage.parentElement;
    if (!host) {
        return false;
    }

    const hostStyle = getComputedStyle(host);
    const padX = (parseFloat(hostStyle.paddingLeft) || 0) + (parseFloat(hostStyle.paddingRight) || 0);
    const padY = (parseFloat(hostStyle.paddingTop) || 0) + (parseFloat(hostStyle.paddingBottom) || 0);
    const availW = host.clientWidth - padX;
    const availH = host.clientHeight - padY;
    const w = card.offsetWidth;
    const h = card.offsetHeight;

    if (!w || !h || availW <= 0 || availH <= 0) {
        return false;
    }

    const k = Math.min(1, availW / w, availH / h);
    scaler.style.transform = `scale(${k})`;
    stage.style.width = `${w * k}px`;
    stage.style.height = `${h * k}px`;
    return true;
}

// 分享卡片预览：固定比例画布时自适应缩放预览，并让正文在画布内自动收缩
export async function prepareShareCard(cardSelector, stageSelector, retry = 0) {
    const card = document.querySelector(cardSelector);
    const stage = document.querySelector(stageSelector);
    if (!card || !stage) {
        return;
    }

    const scaler = card.parentElement;
    if (!scaler) {
        return;
    }

    // 自适应（auto）画布：恢复原样，并清掉固定画布留下的收缩变量，
    // 避免切回 auto 后字号/图片被上一次的值影响
    if (!card.classList.contains('sic--fixed-size')) {
        scaler.style.transform = 'scale(1)';
        stage.style.width = '';
        stage.style.height = '';
        card.style.removeProperty('--sic-fit');
        card.style.removeProperty('--sic-img-max');
        return;
    }

    // 关键：切换尺寸后 aspect-ratio / flex 高度要一到两帧才稳定。立刻读 clientHeight
    // 会拿到旧画布的值，导致 --sic-img-max 按旧尺寸算、图片不随新尺寸自适应。
    await nextFrame();

    // 等待期间用户可能又切了尺寸，重新取节点并确认仍是固定画布
    const c = document.querySelector(cardSelector);
    const s = document.querySelector(stageSelector);
    if (!c || !s || !c.classList.contains('sic--fixed-size')) {
        return;
    }
    const sc = c.parentElement;
    if (!sc) {
        return;
    }

    fitContent(c);
    const ok = fitPreview(c, s, sc);

    if (!ok) {
        // 预览区尺寸还没就绪：稍后重试
        if (retry < 3) {
            setTimeout(() => prepareShareCard(cardSelector, stageSelector, retry + 1), 120);
        }
        return;
    }

    // 图片加载完成后重新测量校正（不阻塞首屏，最多 2 轮）
    if (retry < 2) {
        waitForImages(c).then(async () => {
            const cc = document.querySelector(cardSelector);
            const ss = document.querySelector(stageSelector);
            if (!cc || !ss || !cc.classList.contains('sic--fixed-size')) {
                return;
            }
            const scc = cc.parentElement;
            if (!scc) {
                return;
            }
            // 图片加载会再次改变布局，等一帧让浏览器稳定后再算高度上限
            await nextFrame();
            fitContent(cc);
            fitPreview(cc, ss, scc);
        });
    }
}

export async function getScreenshotStream(selector, proxyUrl, scale = 1) {
    const el = document.querySelector(selector);
    if (!el) {
        return null;
    }

    // 导出前确保卡片内图片已加载，否则 snapdom 会截到空白/半张图
    await waitForImages(el);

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
