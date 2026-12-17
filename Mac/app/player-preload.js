'use strict';
const { contextBridge, ipcRenderer } = require('electron');
contextBridge.exposeInMainWorld('starfmPlayer', {
  state: message => ipcRenderer.send('radio-state', message),
  onCommand: callback => ipcRenderer.on('radio-command', (_event, command) => callback(command)),
  onMetadata: callback => ipcRenderer.on('radio-metadata', (_event, metadata) => callback(metadata))
});
