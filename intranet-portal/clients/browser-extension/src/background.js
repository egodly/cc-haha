// Service Worker：负责截取当前可见标签页截图（popup 通过消息请求）。
chrome.runtime.onMessage.addListener((msg, _sender, sendResponse) => {
  if (msg?.type === 'CAPTURE') {
    chrome.tabs.captureVisibleTab({ format: 'png' }, (dataUrl) => {
      sendResponse({ dataUrl, error: chrome.runtime.lastError?.message })
    })
    return true // 异步响应
  }
  return false
})
