// 通用的元素选择函数
function getElements(target) {
    if (target == null) {
        return [];
    }
    // 将单个元素或选择器转换为数组
    const elements = Array.isArray(target) ? target : [target];

    // 收集所有选中的元素
    const selectedElements = [];
    elements.forEach(item => {
        // 如果是选择器，使用 document.querySelectorAll 获取元素
        const foundElements = typeof item === 'string' ? document.querySelectorAll(item) : [item];
        selectedElements.push(...foundElements);
    });
    return selectedElements;
}

// 防止默认的 mousedown 事件
function preventDefaultOnmousedown(target) {
    const elements = getElements(target);
    elements.forEach(element => {
        if (element) {
            element.addEventListener("mousedown", e => {
                e.preventDefault();
            });
        }
    });
}

function evaluateJavascript(fn) {
    return new Function('return ' + fn)();
}

// 恢复 vditor 全局 content-theme（分享对话框关闭时兜底，防止 dark 样式残留污染其他页面）
function restoreVditorContentTheme(mode, path) {
    try {
        if (window.Vditor && typeof Vditor.setContentTheme === 'function') {
            Vditor.setContentTheme(mode, path);
        }
    } catch (e) {
        // 静默：仅影响主题外观
    }
}

// 切换 vditor 全局代码高亮样式（#vditorHljsStyle 是文档级单例，Vditor 自身只在渲染代码块时更新它）
function setVditorHljsStyle(mode, cdn) {
    try {
        const link = document.getElementById('vditorHljsStyle');
        if (!link || !cdn) {
            return;
        }
        const style = mode === 'dark' ? 'github-dark' : 'github';
        const href = `${cdn.replace(/\/$/, '')}/dist/js/highlight.js/styles/${style}.min.css`;
        if (link.getAttribute('href') !== href) {
            link.setAttribute('href', href);
        }
    } catch (e) {
        // 静默：仅影响代码块配色
    }
}
