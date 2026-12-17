'use strict';
const { contextBridge, ipcRenderer } = require('electron');
contextBridge.exposeInMainWorld('starfmHistory', {
  list: () => ipcRenderer.invoke('history-list'),
  menu: id => ipcRenderer.send('history-menu', id),
  onChange: callback => ipcRenderer.on('history-changed', () => callback()),
  onStatus: callback => ipcRenderer.on('history-status', (_event, status) => callback(status))
});
