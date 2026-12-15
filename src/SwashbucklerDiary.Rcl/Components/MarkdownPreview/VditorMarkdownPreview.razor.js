import { fixOutlientClick } from '../../js/markdown/fixMarkdownOutline.js'

// Store event listeners to prevent duplicates
const eventListeners = new WeakMap();

// KaTeX 单飞加载器：vditor 内部懒加载以"script 标签存在"为幂等判据而非"加载完成"，
// 并发 mathRender 时只有首个真正等待，其余拿到未定义的 katex 直接失败降级；
// 首次 onerror 更会令该会话永久降级。此处自行保证加载完成后才调 mathRender。
let katexLoadPromise = null;

function ensureKatex(cdn) {
    if (window.katex) {
        return Promise.resolve();
    }

    if (!katexLoadPromise) {
        katexLoadPromise = new Promise((resolve, reject) => {
            const base = (cdn || '').replace(/\/$/, '');
            // 清掉 vditor 遗留的半加载标签，规避"标签存在即跳过"的内部实现
            const stale = document.getElementById('vditorKatexScript');
            if (stale) {
                stale.remove();
            }

            if (!document.getElementById('vditorKatexStyle')) {
                const link = document.createElement('link');
                link.id = 'vditorKatexStyle';
                link.rel = 'stylesheet';
                link.href = `${base}/dist/js/katex/katex.min.css?v=0.16.9`;
                document.head.appendChild(link);
            }

            const script = document.createElement('script');
            script.id = 'vditorKatexScript';
            script.src = `${base}/dist/js/katex/katex.min.js`;
            script.onload = () => resolve();
            script.onerror = () => {
                // 失败后重置单飞并移除标签，允许下次渲染重试
                script.remove();
                katexLoadPromise = null;
                reject(new Error('katex load failed'));
            };
            document.head.appendChild(script);
        });
    }

    return katexLoadPromise;
}

// fire-and-forget 回调统一静默：DotNetObjectReference 可能已被 .NET 侧释放
// （切 @key 重建/页面销毁），未处理的 rejection 在 Hybrid 下会上抛 JSException 打穿渲染器
function invokeAfter(dotNetCallbackRef) {
    try {
        dotNetCallbackRef.invokeMethodAsync('After').catch(() => { });
    } catch {
        // 引用已释放时可能同步抛出
    }
}

// 通用脚本单飞加载器：与 vditor 内部"标签存在即跳过"的幂等实现不同，
// 这里以 onload/onerror 为准——先 ensure 完成，vditor 内部再碰到同 id 标签直接跳过时
// 全局对象已就绪，消除并发渲染竞态
const scriptLoads = new Map();

function ensureScript(id, src) {
    if (scriptLoads.has(id)) {
        return scriptLoads.get(id);
    }

    const promise = new Promise((resolve, reject) => {
        const existing = document.getElementById(id);
        if (existing) {
            existing.remove(); // 清掉 vditor 可能留下的半加载标签
        }

        const script = document.createElement('script');
        script.id = id;
        script.src = src;
        script.onload = () => resolve();
        script.onerror = () => {
            script.remove();
            scriptLoads.delete(id); // 失败重置单飞，允许下次渲染重试
            reject(new Error(`${id} load failed`));
        };
        document.head.appendChild(script);
    });
    scriptLoads.set(id, promise);
    return promise;
}

// 按内容检测预载渲染引擎（vditor preview 内部会懒加载同名脚本，先就绪可消除竞态）
async function ensurePreviewEngines(text, cdn) {
    const base = (cdn || '').replace(/\/$/, '');
    const tasks = [];

    if (window.katex || /```math|language-math|\$\$/.test(text)) {
        tasks.push(ensureKatex(base));
    }
    if (/```mermaid/.test(text)) {
        tasks.push(ensureScript('vditorMermaidScript', `${base}/dist/js/mermaid/mermaid.min.js`));
    }
    if (/```flowchart|```flow/.test(text)) {
        tasks.push(ensureScript('vditorFlowchartRenderScript', `${base}/dist/js/flowchart.js/flowchart.min.js`));
    }
    if (/```echarts/.test(text)) {
        tasks.push(ensureScript('vditorEchartsScript', `${base}/dist/js/echarts/echarts.min.js`));
    }
    if (/```mindmap/.test(text)) {
        tasks.push(ensureScript('vditorMindmapScript', `${base}/dist/js/markmap/markmap.min.js`));
    }
    if (/```abc/.test(text)) {
        tasks.push(ensureScript('vditorAbcjsScript', `${base}/dist/js/abcjs/abcjs_basic.min.js`));
    }
    if (/```graphviz|```viz/.test(text)) {
        tasks.push(ensureScript('vditorGraphvizRenderScript', `${base}/dist/js/graphviz/viz.js`));
        tasks.push(ensureScript('vditorGraphvizRenderLiteScript', `${base}/dist/js/graphviz/full.render.js`));
    }

    await Promise.allSettled(tasks);
}

// 渲染失败的扩展块（残缺公式等）被 vditor 写入红色错误文本，恢复为源码文本展示
function downgradeErrorMath(previewElement) {
    previewElement.querySelectorAll('.language-math.vditor-reset--error').forEach(el => {
        const formula = el.getAttribute('data-math');
        if (formula !== null) {
            el.classList.remove('vditor-reset--error');
            el.textContent = formula;
        }
    });
}

// 这些 language-xxx 代码块会被 Vditor 渲染成图表/公式，不是普通代码，不挂复制按钮与语言标签
const DIAGRAM_LANGUAGES = new Set(['mermaid', 'flowchart', 'echarts', 'mindmap', 'plantuml', 'smiles', 'abc', 'graphviz', 'math']);

// 代码块增强：语言标签 + 复制按钮。
// Vditor.preview 自身不给预览态代码块加复制按钮（.vditor-copy 只在编辑模式生成），阅读页/卡片/分享卡此前都缺；
// 幂等：同一 pre 重复执行 after 不会重复插入。
function enhanceCodeBlocks(previewElement) {
    if (!previewElement) {
        return;
    }

    const copyLabel = (window.VditorI18n && window.VditorI18n.copy) || 'Copy';

    previewElement.querySelectorAll('pre > code').forEach(code => {
        const pre = code.parentElement;
        if (!pre || pre.classList.contains('vditor-ir__marker--pre') || pre.classList.contains('vditor-wysiwyg__pre')) {
            return;
        }

        const languageClass = Array.from(code.classList).find(c => c.startsWith('language-')) || '';
        const lang = languageClass.replace('language-', '');
        if (DIAGRAM_LANGUAGES.has(lang)) {
            return;
        }

        if (pre.querySelector('.xnote-code-copy')) {
            return;
        }

        pre.classList.add('xnote-code-block');

        if (lang && lang !== 'plaintext') {
            const badge = document.createElement('span');
            badge.className = 'xnote-code-lang';
            badge.textContent = lang;
            pre.appendChild(badge);
        }

        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'xnote-code-copy';
        button.setAttribute('aria-label', copyLabel);
        button.title = copyLabel;
        button.textContent = '⧉';
        button.addEventListener('click', event => {
            event.preventDefault();
            event.stopPropagation();
            copyTextToClipboard(getCodeText(code)).then(ok => {
                if (!ok) {
                    return;
                }
                button.classList.add('copied');
                button.textContent = '✓';
                clearTimeout(button._xnoteTimer);
                button._xnoteTimer = setTimeout(() => {
                    button.classList.remove('copied');
                    button.textContent = '⧉';
                }, 1500);
            });
        });
        pre.appendChild(button);
    });
}

// 行号开启时 Vditor 会把行号节点追加进 code 内部，复制前先克隆并剔除行号节点
function getCodeText(code) {
    const clone = code.cloneNode(true);
    clone.querySelectorAll('.vditor-linenumber__rows, .vditor-linenumber__temp').forEach(el => el.remove());
    let text = clone.textContent || '';
    if (text.endsWith('\n')) {
        text = text.slice(0, -1);
    }
    return text;
}

function copyTextToClipboard(text) {
    if (navigator.clipboard && navigator.clipboard.writeText) {
        return navigator.clipboard.writeText(text)
            .then(() => true)
            .catch(() => copyWithTextarea(text));
    }
    return Promise.resolve(copyWithTextarea(text));
}

function copyWithTextarea(text) {
    try {
        const area = document.createElement('textarea');
        area.value = text;
        area.setAttribute('readonly', '');
        area.style.position = 'fixed';
        area.style.opacity = '0';
        document.body.appendChild(area);
        area.select();
        const ok = document.execCommand('copy');
        area.remove();
        return ok;
    } catch {
        return false;
    }
}

// 块 ID 增强（Obsidian 风格段落末尾 ` ^blockid`）：
// 正文里保留 ^id 标记（便于再次编辑），预览时把标记从末尾文本节点里隐藏，
// 并给所在段落挂上锚点 id（xnote-block-<小写块id>），供 [[标题#^块]] 链接的 #hash 滚动定位。
// 幂等：同一段落重复执行不会重复处理（标记已删则正则不再命中）。
const BLOCK_MARKER_REGEX = /\s+\^([A-Za-z0-9][A-Za-z0-9_-]*)\s*$/;

function enhanceBlocks(previewElement) {
    if (!previewElement) {
        return;
    }

    previewElement.querySelectorAll('p, li').forEach(el => {
        if (el.closest('pre') || el.classList.contains('vditor-wysiwyg__pre') || el.classList.contains('vditor-ir__marker--pre')) {
            return;
        }
        // li 内含 p 时由内层 p 处理，避免重复
        if (el.tagName === 'LI' && el.querySelector('p')) {
            return;
        }
        // 只处理普通段落：内含代码块/表格的容器不处理
        if (el.querySelector('pre, table, .xnote-code-block')) {
            return;
        }

        const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
        let lastText = null;
        let node;
        while ((node = walker.nextNode())) {
            if (node.nodeValue && node.nodeValue.trim().length > 0) {
                lastText = node;
            }
        }
        if (!lastText) {
            return;
        }

        const match = BLOCK_MARKER_REGEX.exec(lastText.nodeValue);
        if (!match) {
            return;
        }

        lastText.nodeValue = lastText.nodeValue.slice(0, match.index);
        const blockId = 'xnote-block-' + match[1].toLowerCase();
        if (!el.id) {
            el.id = blockId;
        }
    });
}

function preview(dotNetCallbackRef, previewElement, text, options, optimize) {
    if (!previewElement) {
        return;
    }

    if (!text) {
        previewElement.innerHTML = '';
        return;
    }

    // 分享预览等局部主题场景（theme.apply === false）不碰全局 content-theme：
    // vditor 的 theme link 是文档级唯一的，dark.css 无作用域会污染首页/阅读页的同名容器；
    // 深浅效果由容器自身令牌（sic--night 等）承载
    const scopedOptions = { ...options };
    if (scopedOptions.theme && scopedOptions.theme.apply === false) {
        delete scopedOptions.theme;
    }

    // 先把用到的渲染引擎脚本预载完成，再交给 vditor preview，消除并发懒加载竞态
    ensurePreviewEngines(text, scopedOptions.cdn).then(() => {
        if (!previewElement.isConnected) {
            return; // 组件已销毁/DOM 已脱离
        }

        let VditorOptions = {
            ...scopedOptions,
            after: () => {
                processMediaElements(previewElement);
                downgradeErrorMath(previewElement);
                enhanceCodeBlocks(previewElement);
                enhanceBlocks(previewElement);
                if (optimize) {
                    handleUrlHash();
                    fixToc(previewElement);
                    fixAnchorLinkNavigate(dotNetCallbackRef, previewElement);
                }

                invokeAfter(dotNetCallbackRef);
            }
        };
        Vditor.preview(previewElement, text, VditorOptions);
    }).catch(() => {
        // 引擎预载失败不阻塞渲染（vditor 内部仍会自行尝试）
        let VditorOptions = {
            ...scopedOptions,
            after: () => {
                processMediaElements(previewElement);
                downgradeErrorMath(previewElement);
                enhanceCodeBlocks(previewElement);
                enhanceBlocks(previewElement);
                invokeAfter(dotNetCallbackRef);
            }
        };
        Vditor.preview(previewElement, text, VditorOptions);
    });
}

async function md2htmlPreview(dotNetCallbackRef, previewElement, text, options, patch) {
    if (!previewElement) {
        return;
    }

    if (!text) {
        previewElement.innerHTML = '';
        return;
    }

    // 分享预览等局部主题场景（theme.apply === false）不碰全局 content-theme：
    // vditor 的 theme link 是文档级唯一的，dark.css 无作用域会污染首页/阅读页的同名容器；
    // 深浅效果由容器自身令牌（sic--night 等）承载
    const scopedOptions = { ...options };
    const skipContentTheme = scopedOptions.theme && scopedOptions.theme.apply === false;
    if (skipContentTheme) {
        delete scopedOptions.theme;
    }

    let html = await Vditor.md2html(text, scopedOptions);
    previewElement.innerHTML = html;
    previewElement.classList.add("vditor-reset");
    if (scopedOptions.theme) {
        Vditor.setContentTheme(scopedOptions.theme.current, scopedOptions.theme.path);
    }

    // md2html 只产出 .language-math 占位元素，需再调 mathRender 做 KaTeX 渲染（完整 preview 路径内部自带该步骤）
    if (previewElement.querySelector('.language-math')) {
        await ensureKatex(scopedOptions.cdn).catch(() => { });
        if (!previewElement.isConnected) {
            return; // 组件已销毁/DOM 已脱离，终止后续流程
        }

        Vditor.mathRender(previewElement, scopedOptions);
        await waitForMathRender(previewElement);
        if (!previewElement.isConnected) {
            return;
        }

        // 残缺公式（卡片摘要截断等场景）KaTeX 渲染失败会写入红色错误文本，降级为显示公式源码
        downgradeErrorMath(previewElement);
    }

    processMediaElements(previewElement);
    enhanceCodeBlocks(previewElement);
    enhanceBlocks(previewElement);
    if (patch) {
        handleUrlHash();
        fixToc(previewElement);
        fixAnchorLinkNavigate(dotNetCallbackRef, previewElement);
    }

    invokeAfter(dotNetCallbackRef);
}

// mathRender 的 KaTeX 应用是异步过程且无回调，轮询等待占位元素完成渲染（上限 5s），超时也不阻塞后续流程
function waitForMathRender(previewElement) {
    return new Promise(resolve => {
        const t0 = Date.now();
        const timer = setInterval(() => {
            if (!previewElement.isConnected) {
                // 元素已脱离 DOM（组件销毁/切 key），立即终止，不再空转
                clearInterval(timer);
                resolve();
                return;
            }

            const pending = Array.from(previewElement.querySelectorAll('.language-math'))
                .some(el => !el.querySelector('.katex') && !el.classList.contains('vditor-reset--error'));
            if (!pending || Date.now() - t0 > 5000) {
                clearInterval(timer);
                resolve();
            }
        }, 150);
    });
}

function renderOutline(previewElement, outlineElement) {
    if (!previewElement || !outlineElement) {
        return;
    }

    Vditor.outlineRender(previewElement, outlineElement);
    fixOutlientClick(outlineElement.firstElementChild, previewElement);
}

async function renderLazyLoadingImage(element) {
    if (!element) {
        return;
    }

    if (!("IntersectionObserver" in window)) {
        return;
    }

    const imgs = element.querySelectorAll("img[data-src]");
    await Promise.all(Array.from(imgs).map(loadImageImmediately));
}

function loadImageImmediately(img) {
    return new Promise((resolve) => {
        const src = img.getAttribute("data-src");
        if (!src) return resolve();
        img.src = src;
        img.removeAttribute("data-src");
        img.onload = img.onerror = () => resolve();
    });
}

function processMediaElements(previewElement) {
    processVideos(previewElement);
    processIframes(previewElement);
}

//fix Video Not Display First Frame
function processVideos(element) {
    element.querySelectorAll("video").forEach(video => {
        video.playsInline = true;

        if (video.src) {
            const url = new URL(video.src);
            if (!url.hash) {
                video.src = `${video.src}#t=0.1`;
            }
            return;
        }

        video.querySelectorAll('source[src]').forEach(source => {
            const url = new URL(source.src);
            if (!url.hash) {
                source.src = `${source.src}#t=0.1`;
            }
        });
    });
}

//fix Iframe AllowFullscreen
function processIframes(element) {
    element.querySelectorAll("iframe").forEach(iframe => {
        iframe.allowFullscreen = true;
    });
}

function handleUrlHash() {
    if (!location.hash) return;

    const anchor = decodeURIComponent(location.hash.substring(1));
    const targetElement = document.getElementById(anchor);
    if (targetElement) {
        targetElement.scrollIntoView({ behavior: "smooth" });
    }
}

function fixToc(previewElement) {
    fixOutlientClick(previewElement, previewElement);
}

function fixAnchorLinkNavigate(dotNetCallbackRef, element) {
    const eventListener = eventListeners.get(element);
    if (eventListener) {
        return;
    }

    const clickHandler = (event) => {
        const link = event.target.closest("a[href^='#']");
        if (!link) {
            return;
        }

        event.preventDefault();
        const hash = link.getAttribute('href');
        const url = new URL(window.location.href);
        url.hash = hash;
        dotNetCallbackRef.invokeMethodAsync('NavigateToReplace', url.toString());

        const targetElement = document.querySelector(decodeURIComponent(hash));
        if (targetElement) {
            setTimeout(() => {
                targetElement.scrollIntoView({ behavior: "smooth" });
            }, 100);
        }
    }

    element.addEventListener('click', clickHandler);
    eventListeners.set(element, clickHandler);
}

export { preview, md2htmlPreview, renderLazyLoadingImage, renderOutline }
