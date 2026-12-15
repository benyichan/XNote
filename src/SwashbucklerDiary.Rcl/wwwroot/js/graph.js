// XNote 知识图谱：自研 canvas 力导向图（无外部依赖，离线可用）。
// 节点 = 日记，边 = 链接索引里的已解析引用（虚线 = 嵌入 ![[...]]）。
// 交互：点按节点选中并高亮邻居，再点一次打开该日记；拖动节点可调整位置；
//       双指捏合 / 鼠标滚轮缩放；拖动空白平移；点击空白取消选中。
// 配色跟随 App 主题：读取 canvas 继承的 CSS 变量 --m-theme-primary / --m-theme-on-surface。

let state = null;

export function dispose() {
    if (!state) {
        return;
    }
    const current = state;
    state = null;
    current.destroyed = true;
    cancelAnimationFrame(current.raf);
    current.cleanup.forEach(fn => {
        try {
            fn();
        } catch {
            // 忽略清理异常
        }
    });
    if (current.resizeObserver) {
        current.resizeObserver.disconnect();
    }
    if (current.canvas && current.canvas.parentElement) {
        current.canvas.parentElement.removeChild(current.canvas);
    }
}

export function render(container, nodesData, edgesData, dotNetRef) {
    dispose();
    if (!container) {
        return;
    }

    const canvas = document.createElement('canvas');
    canvas.className = 'xnote-graph-canvas';
    container.appendChild(canvas);
    const ctx = canvas.getContext('2d');
    const computed = getComputedStyle(canvas);
    const primary = (computed.getPropertyValue('--m-theme-primary') || '63, 167, 160').trim();
    const onSurface = (computed.getPropertyValue('--m-theme-on-surface') || '40, 40, 40').trim();

    const nodes = (nodesData || []).map(n => ({
        id: n.id,
        title: n.title || '',
        x: 0,
        y: 0,
        vx: 0,
        vy: 0,
        r: 6,
    }));
    const byId = new Map(nodes.map(n => [n.id, n]));
    const edges = [];
    const degree = new Map();
    (edgesData || []).forEach(e => {
        const s = byId.get(e.source);
        const t = byId.get(e.target);
        if (!s || !t || s === t) {
            return;
        }
        edges.push({ s, t, embed: !!e.embed });
        degree.set(s.id, (degree.get(s.id) || 0) + 1);
        degree.set(t.id, (degree.get(t.id) || 0) + 1);
    });

    let maxDegree = 1;
    degree.forEach(v => {
        if (v > maxDegree) {
            maxDegree = v;
        }
    });
    nodes.forEach(n => {
        const d = degree.get(n.id) || 0;
        n.r = 5 + 5 * Math.sqrt(d / maxDegree);
    });

    let w = 0;
    let h = 0;
    let dpr = 1;

    // 视图变换：screen = world * k + (tx, ty)。力导向物理仍在世界坐标 [0,w]x[0,h] 内进行。
    const MIN_SCALE = 0.35;
    const MAX_SCALE = 3.5;
    const PAN_SLACK = 80;
    const view = { k: 1, tx: 0, ty: 0 };

    function clampPan() {
        if (!w || !h) {
            return;
        }
        const scaledW = w * view.k;
        const scaledH = h * view.k;
        const minTx = Math.min(0, w - scaledW) - PAN_SLACK;
        const maxTx = Math.max(0, w - scaledW) + PAN_SLACK;
        const minTy = Math.min(0, h - scaledH) - PAN_SLACK;
        const maxTy = Math.max(0, h - scaledH) + PAN_SLACK;
        view.tx = Math.max(minTx, Math.min(maxTx, view.tx));
        view.ty = Math.max(minTy, Math.min(maxTy, view.ty));
    }

    // 以屏幕坐标 (sx, sy) 为锚点缩放到 nextK，保持锚点下的世界坐标不动
    function zoomAt(sx, sy, nextK) {
        nextK = Math.max(MIN_SCALE, Math.min(MAX_SCALE, nextK));
        if (nextK === view.k) {
            return;
        }
        const wx = (sx - view.tx) / view.k;
        const wy = (sy - view.ty) / view.k;
        view.k = nextK;
        view.tx = sx - wx * nextK;
        view.ty = sy - wy * nextK;
        clampPan();
        dirty = true;
    }

    function screenToWorld(point) {
        return {
            x: (point.x - view.tx) / view.k,
            y: (point.y - view.ty) / view.k,
        };
    }

    function resize() {
        w = container.clientWidth || window.innerWidth || 320;
        h = container.clientHeight || window.innerHeight || 480;
        dpr = window.devicePixelRatio || 1;
        canvas.width = Math.max(1, Math.floor(w * dpr));
        canvas.height = Math.max(1, Math.floor(h * dpr));
        canvas.style.width = w + 'px';
        canvas.style.height = h + 'px';
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        clampPan();
    }

    resize();

    // 初始位置：按圆环分布，避免全部挤在原点
    const initialRadius = Math.min(w, h) * 0.33;
    nodes.forEach((n, i) => {
        const angle = (i / Math.max(1, nodes.length)) * Math.PI * 2;
        const r = initialRadius * (0.75 + Math.random() * 0.35);
        n.x = w / 2 + Math.cos(angle) * r;
        n.y = h / 2 + Math.sin(angle) * r;
    });

    let alpha = 1;
    let selectedId = null;
    let hoverId = null;
    let neighbors = new Set();
    let dragging = null;
    let panning = null;
    let panMoved = false;
    let dragMoved = false;
    let pointerStart = null;
    let pinch = null;
    let dirty = true;
    const activePointers = new Map();

    function select(id) {
        selectedId = id;
        neighbors = new Set();
        if (id) {
            edges.forEach(e => {
                if (e.s.id === id) {
                    neighbors.add(e.t.id);
                }
                if (e.t.id === id) {
                    neighbors.add(e.s.id);
                }
            });
        }
        dirty = true;
    }

    function tick() {
        const cx = w / 2;
        const cy = h / 2;

        // 节点间斥力
        const charge = 60 + 1400 * alpha;
        for (let i = 0; i < nodes.length; i++) {
            const a = nodes[i];
            for (let j = i + 1; j < nodes.length; j++) {
                const b = nodes[j];
                let dx = b.x - a.x;
                let dy = b.y - a.y;
                let d2 = dx * dx + dy * dy;
                if (d2 < 1) {
                    dx = Math.random() - 0.5;
                    dy = Math.random() - 0.5;
                    d2 = 1;
                }
                if (d2 > 90000) {
                    continue;
                }
                const d = Math.sqrt(d2);
                const f = charge / d2;
                const fx = (dx / d) * f;
                const fy = (dy / d) * f;
                a.vx -= fx;
                a.vy -= fy;
                b.vx += fx;
                b.vy += fy;
            }
        }

        // 边的弹簧拉力
        const linkDistance = Math.min(140, Math.max(64, Math.sqrt((w * h) / Math.max(1, nodes.length)) * 0.55));
        edges.forEach(e => {
            const dx = e.t.x - e.s.x;
            const dy = e.t.y - e.s.y;
            const d = Math.max(1, Math.hypot(dx, dy));
            const f = (d - linkDistance) * 0.014 * (0.4 + alpha * 0.6);
            const fx = (dx / d) * f;
            const fy = (dy / d) * f;
            e.s.vx += fx;
            e.s.vy += fy;
            e.t.vx -= fx;
            e.t.vy -= fy;
        });

        // 向心力 + 阻尼 + 边界约束
        nodes.forEach(n => {
            if (n === dragging) {
                n.vx = 0;
                n.vy = 0;
                return;
            }
            n.vx += (cx - n.x) * 0.012;
            n.vy += (cy - n.y) * 0.012;
            n.vx *= 0.86;
            n.vy *= 0.86;
            const speed = Math.hypot(n.vx, n.vy);
            if (speed > 28) {
                n.vx = (n.vx / speed) * 28;
                n.vy = (n.vy / speed) * 28;
            }
            n.x += n.vx;
            n.y += n.vy;
            n.x = Math.max(n.r + 6, Math.min(w - n.r - 6, n.x));
            n.y = Math.max(n.r + 6, Math.min(h - n.r - 6, n.y));
        });
    }

    function draw() {
        ctx.clearRect(0, 0, w, h);
        const k = view.k;
        const tx = view.tx;
        const ty = view.ty;

        edges.forEach(e => {
            const highlight = selectedId && (e.s.id === selectedId || e.t.id === selectedId);
            ctx.strokeStyle = highlight ? `rgba(${primary}, 0.85)` : `rgba(${onSurface}, 0.16)`;
            ctx.lineWidth = highlight ? 1.6 : 1;
            if (e.embed) {
                ctx.setLineDash([4, 4]);
            }
            ctx.beginPath();
            ctx.moveTo(e.s.x * k + tx, e.s.y * k + ty);
            ctx.lineTo(e.t.x * k + tx, e.t.y * k + ty);
            ctx.stroke();
            ctx.setLineDash([]);
        });

        nodes.forEach(n => {
            const isSelected = n.id === selectedId;
            const isHover = n.id === hoverId;
            const dim = selectedId && !isSelected && !neighbors.has(n.id);
            const px = n.x * k + tx;
            const py = n.y * k + ty;
            const rr = Math.max(2.5, n.r * k);
            ctx.globalAlpha = dim ? 0.22 : 1;
            ctx.beginPath();
            ctx.arc(px, py, rr + (isHover || isSelected ? 1.5 : 0), 0, Math.PI * 2);
            ctx.fillStyle = (isHover || isSelected) ? `rgb(${primary})` : `rgba(${primary}, 0.85)`;
            ctx.fill();
            if (isSelected) {
                ctx.lineWidth = 2;
                ctx.strokeStyle = `rgba(${onSurface}, 0.5)`;
                ctx.stroke();
            }
            // 标签保持屏幕字号恒定，缩放后仍可读
            ctx.font = `${isSelected ? '600 ' : ''}11px -apple-system, "PingFang SC", "Microsoft YaHei", sans-serif`;
            ctx.textAlign = 'center';
            ctx.textBaseline = 'top';
            ctx.fillStyle = `rgba(${onSurface}, ${dim ? 0.3 : 0.8})`;
            ctx.fillText(n.title, px, py + rr + 4);
            ctx.globalAlpha = 1;
        });
    }

    function frame() {
        if (state && !state.destroyed) {
            if (alpha > 0.02) {
                tick();
                dirty = true;
            }
            if (dirty) {
                draw();
                dirty = false;
            }
            state.raf = requestAnimationFrame(frame);
        }
    }

    function localPoint(event) {
        const rect = canvas.getBoundingClientRect();
        return { x: event.clientX - rect.left, y: event.clientY - rect.top };
    }

    function hitTest(point) {
        const k = view.k;
        const tx = view.tx;
        const ty = view.ty;
        for (let i = nodes.length - 1; i >= 0; i--) {
            const n = nodes[i];
            const px = n.x * k + tx;
            const py = n.y * k + ty;
            const rr = Math.max(2.5, n.r * k) + 10;
            if (Math.hypot(px - point.x, py - point.y) <= rr) {
                return n;
            }
        }
        return null;
    }

    function startPinch() {
        const points = Array.from(activePointers.values()).slice(0, 2);
        const a = points[0];
        const b = points[1];
        const dist = Math.max(1, Math.hypot(a.x - b.x, a.y - b.y));
        const centerX = (a.x + b.x) / 2;
        const centerY = (a.y + b.y) / 2;
        pinch = {
            startDist: dist,
            startK: view.k,
            worldX: (centerX - view.tx) / view.k,
            worldY: (centerY - view.ty) / view.k,
        };
        // 进入捏合后取消单指拖动/平移，避免误触
        dragging = null;
        panning = null;
        pointerStart = null;
        dragMoved = true;
    }

    function onPointerDown(event) {
        const point = localPoint(event);
        activePointers.set(event.pointerId, point);

        if (activePointers.size >= 2) {
            startPinch();
            return;
        }

        if (event.pointerType !== 'mouse') {
            hoverId = null;
        }
        const hit = hitTest(point);
        pointerStart = point;
        dragMoved = false;
        if (hit) {
            dragging = hit;
            try {
                canvas.setPointerCapture(event.pointerId);
            } catch {
                // 某些 WebView 不支持 pointer capture，可忽略
            }
        } else {
            panning = { startTx: view.tx, startTy: view.ty };
            panMoved = false;
        }
    }

    function onPointerMove(event) {
        const point = localPoint(event);
        if (activePointers.has(event.pointerId)) {
            activePointers.set(event.pointerId, point);
        }

        // 双指捏合缩放（同时跟随两指中点平移）
        if (pinch && activePointers.size >= 2) {
            const points = Array.from(activePointers.values()).slice(0, 2);
            const a = points[0];
            const b = points[1];
            const dist = Math.max(1, Math.hypot(a.x - b.x, a.y - b.y));
            const centerX = (a.x + b.x) / 2;
            const centerY = (a.y + b.y) / 2;
            const nextK = Math.max(MIN_SCALE, Math.min(MAX_SCALE, pinch.startK * (dist / pinch.startDist)));
            view.k = nextK;
            view.tx = centerX - pinch.worldX * nextK;
            view.ty = centerY - pinch.worldY * nextK;
            clampPan();
            dirty = true;
            return;
        }

        // 拖动空白平移画布
        if (panning) {
            if (pointerStart) {
                const dx = point.x - pointerStart.x;
                const dy = point.y - pointerStart.y;
                if (Math.hypot(dx, dy) > 6) {
                    panMoved = true;
                }
                view.tx = panning.startTx + dx;
                view.ty = panning.startTy + dy;
                clampPan();
                dirty = true;
            }
            return;
        }

        if (dragging) {
            if (pointerStart && Math.hypot(point.x - pointerStart.x, point.y - pointerStart.y) > 6) {
                dragMoved = true;
            }
            const world = screenToWorld(point);
            dragging.x = Math.max(dragging.r + 6, Math.min(w - dragging.r - 6, world.x));
            dragging.y = Math.max(dragging.r + 6, Math.min(h - dragging.r - 6, world.y));
            alpha = Math.max(alpha, 0.35);
            dirty = true;
            return;
        }

        if (event.pointerType !== 'mouse') {
            return;
        }
        const hit = hitTest(point);
        const nextHover = hit ? hit.id : null;
        if (nextHover !== hoverId) {
            hoverId = nextHover;
            canvas.style.cursor = hit ? 'pointer' : 'grab';
            dirty = true;
        }
    }

    function onPointerUp(event) {
        const hadPinch = !!pinch;
        activePointers.delete(event.pointerId);
        if (activePointers.size < 2) {
            pinch = null;
        }
        if (hadPinch) {
            // 捏合期间不触发节点点击，等待下一次单指操作
            dragging = null;
            panning = null;
            pointerStart = null;
            dragMoved = true;
            dirty = true;
            return;
        }

        if (dragging) {
            const node = dragging;
            dragging = null;
            try {
                canvas.releasePointerCapture(event.pointerId);
            } catch {
                // 忽略
            }
            if (!dragMoved) {
                if (selectedId === node.id) {
                    // 再次点按已选中的节点 = 打开日记
                    if (dotNetRef) {
                        dotNetRef.invokeMethodAsync('OpenDiary', node.id).catch(() => { });
                    }
                } else {
                    select(node.id);
                }
            }
            pointerStart = null;
            dirty = true;
            return;
        }

        if (panning) {
            const moved = panMoved;
            panning = null;
            pointerStart = null;
            if (!moved && selectedId) {
                // 点空白：取消选中
                select(null);
            }
            dirty = true;
            return;
        }

        pointerStart = null;
    }

    function onPointerCancel(event) {
        activePointers.delete(event.pointerId);
        if (activePointers.size < 2) {
            pinch = null;
        }
        dragging = null;
        panning = null;
        pointerStart = null;
        dirty = true;
    }

    function onWheel(event) {
        event.preventDefault();
        const point = localPoint(event);
        const delta = event.deltaMode === 1 ? event.deltaY * 16 : event.deltaY;
        const factor = Math.exp(-delta * 0.0015);
        zoomAt(point.x, point.y, view.k * factor);
    }

    function onPointerLeave() {
        if (hoverId) {
            hoverId = null;
            canvas.style.cursor = 'default';
            dirty = true;
        }
    }

    canvas.addEventListener('pointerdown', onPointerDown);
    canvas.addEventListener('pointermove', onPointerMove);
    canvas.addEventListener('pointerup', onPointerUp);
    canvas.addEventListener('pointercancel', onPointerCancel);
    canvas.addEventListener('pointerleave', onPointerLeave);
    canvas.addEventListener('wheel', onWheel, { passive: false });

    let resizeObserver = null;
    if (typeof ResizeObserver !== 'undefined') {
        resizeObserver = new ResizeObserver(() => {
            resize();
            dirty = true;
        });
        resizeObserver.observe(container);
    }
    const onWindowResize = () => {
        resize();
        dirty = true;
    };
    window.addEventListener('resize', onWindowResize);

    state = {
        canvas,
        destroyed: false,
        raf: 0,
        resizeObserver,
        api: {
            zoomBy(factor) {
                zoomAt(w / 2, h / 2, view.k * factor);
            },
            reset() {
                view.k = 1;
                view.tx = 0;
                view.ty = 0;
                clampPan();
                dirty = true;
            },
        },
        cleanup: [
            () => canvas.removeEventListener('pointerdown', onPointerDown),
            () => canvas.removeEventListener('pointermove', onPointerMove),
            () => canvas.removeEventListener('pointerup', onPointerUp),
            () => canvas.removeEventListener('pointercancel', onPointerCancel),
            () => canvas.removeEventListener('pointerleave', onPointerLeave),
            () => canvas.removeEventListener('wheel', onWheel),
            () => window.removeEventListener('resize', onWindowResize),
        ],
    };
    dirty = true;
    frame();
}

export function notifyThemeChanged() {
    // 图谱页重新加载时按最新主题取色即可；保留接口避免调用方报错
}

export function zoomIn() {
    if (state?.api) {
        state.api.zoomBy(1.25);
    }
}

export function zoomOut() {
    if (state?.api) {
        state.api.zoomBy(0.8);
    }
}

export function resetView() {
    if (state?.api) {
        state.api.reset();
    }
}
