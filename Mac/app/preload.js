'use strict';
const { contextBridge, ipcRenderer } = require('electron');
contextBridge.exposeInMainWorld('starfm', {
  rows: () => ipcRenderer.invoke('toast-rows'),
  ready: height => ipcRenderer.send('toast-ready', height),
  dismiss: () => ipcRenderer.send('toast-dismiss')
});
