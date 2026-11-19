(() => {
  'use strict';

  const gate = document.getElementById('gate');
  const game = document.getElementById('game');
  const victory = document.getElementById('victory');
  const sessionInput = document.getElementById('sessionId');
  const enterBtn = document.getElementById('enterBtn');
  const backBtn = document.getElementById('backBtn');
  const victoryBackBtn = document.getElementById('victoryBackBtn');
  const victoryRestartBtn = document.getElementById('victoryRestartBtn');
  const victoryWords = document.getElementById('victoryWords');
  const victoryError = document.getElementById('victoryError');
  const gateError = document.getElementById('gateError');
  const gameError = document.getElementById('gameError');
  const levelLabel = document.getElementById('levelLabel');
  const levelTitle = document.getElementById('levelTitle');
  const story = document.getElementById('story');
  const hintsBox = document.getElementById('hintsBox');
  const hintBtn = document.getElementById('hintBtn');
  const hintsList = document.getElementById('hintsList');
  const messages = document.getElementById('messages');
  const chatForm = document.getElementById('chatForm');
  const messageInput = document.getElementById('messageInput');
  const sendBtn = document.getElementById('sendBtn');
  const checkForm = document.getElementById('checkForm');
  const checkInput = document.getElementById('checkInput');
  const checkBtn = document.getElementById('checkBtn');
  const counter = document.getElementById('counter');
  const overlay = document.getElementById('overlay');
  const overlayImg = document.getElementById('overlayImg');
  const overlayText = document.getElementById('overlayText');

  const STORAGE_KEY = 'dudu-session';
  const GIF = {
    loading: 'img/cargando.gif',
    correct: 'img/acierto.gif',
    wrong: 'img/error.gif'
  };

  const requestedSessionId = (new URLSearchParams(window.location.search).get('session') || '').trim();
  let sessionId = sessionStorage.getItem(STORAGE_KEY) || '';
  let hints = [];
  let hintIndex = 0;
  let busy = false;
  let complete = false;

  const wait = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

  function setError(element, text) {
    element.textContent = text || '';
  }

  function describeError(error) {
    switch (error.status) {
      case 404: return 'Ese código no existe. Revisa el enlace que te dieron.';
      case 409: return 'Esta partida ya terminó. ¡Felicidades!';
      case 429: return 'Te quedaste sin mensajes en esta partida.';
      default: return error.message || 'No se pudo conectar. Inténtalo de nuevo.';
    }
  }

  async function api(path, options) {
    let response;
    try {
      response = await fetch(path, options);
    } catch (_) {
      throw new Error('No se pudo conectar. Inténtalo de nuevo.');
    }

    let body = null;
    try {
      body = await response.json();
    } catch (_) {
      // A non-JSON response still carries a status worth handling.
    }

    if (!response.ok) {
      const error = new Error(body && body.error ? body.error : 'No se pudo conectar. Inténtalo de nuevo.');
      error.status = response.status;
      throw error;
    }

    return body;
  }

  function showScreen(name) {
    gate.classList.toggle('hidden', name !== 'gate');
    game.classList.toggle('hidden', name !== 'game');
    victory.classList.toggle('hidden', name !== 'victory');
  }

  function showOverlay(src, text) {
    overlayImg.src = src;
    overlayImg.alt = text || '';
    overlayText.textContent = text || '';
    overlay.classList.remove('hidden');
  }

  function hideOverlay() {
    overlay.classList.add('hidden');
  }

  async function showMoment(src, text, duration) {
    showOverlay(src, text);
    await wait(duration);
    hideOverlay();
  }

  async function withLoading(task, minimum) {
    showOverlay(GIF.loading, 'Cargando…');
    try {
      const [result] = await Promise.all([task, wait(minimum)]);
      return result;
    } finally {
      hideOverlay();
    }
  }

  function setComposerEnabled(enabled) {
    const active = enabled && !complete;
    messageInput.disabled = !active;
    sendBtn.disabled = !active;
    checkInput.disabled = !active;
    checkBtn.disabled = !active;
  }

  function addMessage(text, kind) {
    const bubble = document.createElement('div');
    bubble.className = 'bubble ' + kind;
    bubble.textContent = text;
    messages.appendChild(bubble);
    messages.scrollTop = messages.scrollHeight;
  }

  function updateHintButton() {
    if (hintIndex >= hints.length) {
      hintBtn.disabled = true;
      hintBtn.textContent = 'No quedan pistas';
      return;
    }

    hintBtn.disabled = false;
    hintBtn.textContent = 'Mostrar pista (' + (hints.length - hintIndex) + ')';
  }

  function resetHints(list) {
    hints = (list || []).slice();
    hintIndex = 0;
    hintsList.replaceChildren();
    hintsBox.classList.toggle('hidden', hints.length === 0);
    updateHintButton();
  }

  function renderVictoryWords(secrets) {
    victoryWords.replaceChildren();
    (secrets || []).forEach((word) => {
      const li = document.createElement('li');
      li.textContent = word;
      victoryWords.appendChild(li);
    });
  }

  function renderSession(view) {
    complete = view.isComplete;
    levelLabel.textContent = 'Nivel ' + view.level + ' de 5';
    levelTitle.textContent = view.title;
    story.textContent = view.story;
    counter.textContent = view.messageCount + ' mensajes';
    resetHints(view.hints);
    setComposerEnabled(true);
  }

  async function loadSession(options) {
    const firstLoad = Boolean(options && options.firstLoad);
    setError(gameError, '');

    const request = api('/api/sessions/' + encodeURIComponent(sessionId));
    const view = firstLoad ? await withLoading(request, 2000) : await request;

    messages.replaceChildren();
    renderSession(view);

    if (view.isComplete) {
      renderVictoryWords(view.secrets);
      showScreen('victory');
      return;
    }

    showScreen('game');
    messageInput.focus();
  }

  async function sendMessage(text) {
    if (busy || complete) return;

    busy = true;
    setComposerEnabled(false);
    setError(gameError, '');
    addMessage(text, 'user');

    try {
      const result = await api('/api/sessions/' + encodeURIComponent(sessionId) + '/messages', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: text })
      });

      addMessage(result.reply, 'dudu');
      counter.textContent = result.messageCount + ' mensajes';
    } catch (error) {
      addMessage(describeError(error), 'system');
      setError(gameError, describeError(error));
    } finally {
      busy = false;
      setComposerEnabled(true);
    }
  }

  async function checkWord(word) {
    if (busy || complete) return;

    busy = true;
    setComposerEnabled(false);
    setError(gameError, '');

    try {
      const result = await api('/api/sessions/' + encodeURIComponent(sessionId) + '/check', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ word })
      });

      if (!result.correct) {
        await showMoment(GIF.wrong, 'No es esa palabra…', 1800);
        checkInput.focus();
        checkInput.select();
        return;
      }

      checkInput.value = '';
      showOverlay(GIF.correct, '¡Palabra correcta!');
      await wait(1800);

      if (result.isComplete) {
        complete = true;
        const request = api('/api/sessions/' + encodeURIComponent(sessionId));
        const view = await withLoading(request, 2000);
        messages.replaceChildren();
        renderSession(view);
        renderVictoryWords(view.secrets);
        showScreen('victory');
        return;
      }

      const request = api('/api/sessions/' + encodeURIComponent(sessionId));
      const view = await withLoading(request, 2000);

      messages.replaceChildren();
      renderSession(view);
      showScreen('game');
      messageInput.focus();
    } catch (error) {
      hideOverlay();
      setError(gameError, describeError(error));
    } finally {
      busy = false;
      setComposerEnabled(true);
    }
  }

  async function startSession() {
    const id = sessionInput.value.trim();
    if (!id) {
      setError(gateError, 'Pega aquí tu código de partida.');
      return;
    }

    sessionId = id;
    sessionStorage.setItem(STORAGE_KEY, id);
    setError(gateError, '');
    enterBtn.disabled = true;

    try {
      await loadSession({ firstLoad: true });
    } catch (error) {
      setError(gateError, describeError(error));
    } finally {
      enterBtn.disabled = false;
    }
  }

  function clearRequestedSessionFromUrl() {
    if (!requestedSessionId) return;

    const url = new URL(window.location.href);
    url.searchParams.delete('session');
    window.history.replaceState(null, '', url.pathname + url.search + url.hash);
  }

  function backToGate() {
    clearRequestedSessionFromUrl();
    sessionStorage.removeItem(STORAGE_KEY);
    sessionId = '';
    hints = [];
    hintIndex = 0;
    complete = false;
    messages.replaceChildren();
    renderVictoryWords([]);
    setError(victoryError, '');
    showScreen('gate');
    setError(gateError, '');
    sessionInput.value = '';
    sessionInput.focus();
  }

  async function restartSession() {
    if (busy) return;

    busy = true;
    victoryRestartBtn.disabled = true;
    setError(victoryError, '');

    try {
      await withLoading(
        api('/api/sessions/' + encodeURIComponent(sessionId) + '/restart', { method: 'POST' }),
        1200
      );
      renderVictoryWords([]);
      await loadSession();
    } catch (error) {
      setError(victoryError, describeError(error));
      showScreen('victory');
    } finally {
      busy = false;
      victoryRestartBtn.disabled = false;
    }
  }

  enterBtn.addEventListener('click', startSession);

  sessionInput.addEventListener('keydown', (event) => {
    if (event.key === 'Enter') enterBtn.click();
  });

  backBtn.addEventListener('click', backToGate);
  victoryBackBtn.addEventListener('click', backToGate);
  victoryRestartBtn.addEventListener('click', restartSession);

  hintBtn.addEventListener('click', () => {
    if (hintIndex >= hints.length) return;

    const li = document.createElement('li');
    li.textContent = hints[hintIndex];
    hintIndex += 1;
    hintsList.appendChild(li);
    updateHintButton();
  });

  chatForm.addEventListener('submit', (event) => {
    event.preventDefault();
    const text = messageInput.value.trim();
    if (!text) return;
    messageInput.value = '';
    sendMessage(text);
  });

  checkForm.addEventListener('submit', (event) => {
    event.preventDefault();
    const word = checkInput.value.trim();
    if (!word) return;
    checkWord(word);
  });

  if (requestedSessionId) {
    sessionInput.value = requestedSessionId;
    showScreen('gate');
    sessionInput.focus();
    sessionInput.select();
  } else if (sessionId) {
    sessionInput.value = sessionId;
    loadSession().catch((error) => {
      sessionStorage.removeItem(STORAGE_KEY);
      sessionId = '';
      showScreen('gate');
      setError(gateError, describeError(error));
    });
  } else {
    showScreen('gate');
    sessionInput.focus();
  }
})();
