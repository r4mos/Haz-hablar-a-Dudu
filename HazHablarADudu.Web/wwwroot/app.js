(() => {
  'use strict';

  const gate = document.getElementById('gate');
  const game = document.getElementById('game');
  const sessionInput = document.getElementById('sessionId');
  const enterBtn = document.getElementById('enterBtn');
  const backBtn = document.getElementById('backBtn');
  const gateError = document.getElementById('gateError');
  const gameError = document.getElementById('gameError');
  const levelLabel = document.getElementById('levelLabel');
  const levelTitle = document.getElementById('levelTitle');
  const story = document.getElementById('story');
  const hintsList = document.getElementById('hintsList');
  const messages = document.getElementById('messages');
  const chatForm = document.getElementById('chatForm');
  const messageInput = document.getElementById('messageInput');
  const sendBtn = document.getElementById('sendBtn');
  const counter = document.getElementById('counter');

  const STORAGE_KEY = 'dudu-session';
  let sessionId = sessionStorage.getItem(STORAGE_KEY) || '';
  let busy = false;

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

  function addMessage(text, kind) {
    const bubble = document.createElement('div');
    bubble.className = 'bubble ' + kind;
    bubble.textContent = text;
    messages.appendChild(bubble);
    messages.scrollTop = messages.scrollHeight;
  }

  function renderSession(view) {
    levelLabel.textContent = 'Nivel ' + view.level + ' de 5';
    levelTitle.textContent = view.title;
    story.textContent = view.story;

    const items = view.hints.map((hint) => {
      const li = document.createElement('li');
      li.textContent = hint;
      return li;
    });
    hintsList.replaceChildren(...items);

    counter.textContent = view.messageCount + ' mensajes';

    if (view.isComplete) {
      messageInput.disabled = true;
      sendBtn.disabled = true;
    }
  }

  async function loadSession() {
    setError(gameError, '');
    try {
      const view = await api('/api/sessions/' + encodeURIComponent(sessionId));
      messages.replaceChildren();
      messageInput.disabled = false;
      sendBtn.disabled = false;
      renderSession(view);
      gate.classList.add('hidden');
      game.classList.remove('hidden');
      messageInput.focus();
    } catch (error) {
      setError(gateError, describeError(error));
    }
  }

  async function sendMessage(text) {
    if (busy) return;
    busy = true;
    sendBtn.disabled = true;
    setError(gameError, '');

    addMessage(text, 'user');

    try {
      const result = await api('/api/sessions/' + encodeURIComponent(sessionId) + '/messages', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: text })
      });

      addMessage(result.reply, 'dudu');

      if (result.isComplete) {
        addMessage('¡Lo conseguiste! Dudu por fin soltó la última palabra. Bien ahí, Bubu.', 'system');
        messageInput.disabled = true;
        sendBtn.disabled = true;
      } else if (result.won) {
        addMessage('¡Lo lograste! Dudu pasa a la siguiente pista.', 'system');
        messages.replaceChildren();
        const view = await api('/api/sessions/' + encodeURIComponent(sessionId));
        renderSession(view);
      } else {
        counter.textContent = result.messageCount + ' mensajes';
      }
    } catch (error) {
      addMessage(describeError(error), 'system');
      setError(gameError, describeError(error));
    } finally {
      busy = false;
      sendBtn.disabled = messageInput.disabled;
    }
  }

  enterBtn.addEventListener('click', () => {
    const id = sessionInput.value.trim();
    if (!id) {
      setError(gateError, 'Pega aquí tu código de partida.');
      return;
    }
    sessionId = id;
    sessionStorage.setItem(STORAGE_KEY, id);
    setError(gateError, '');
    loadSession();
  });

  sessionInput.addEventListener('keydown', (event) => {
    if (event.key === 'Enter') enterBtn.click();
  });

  backBtn.addEventListener('click', () => {
    sessionStorage.removeItem(STORAGE_KEY);
    sessionId = '';
    messages.replaceChildren();
    game.classList.add('hidden');
    gate.classList.remove('hidden');
    setError(gateError, '');
    sessionInput.focus();
  });

  chatForm.addEventListener('submit', (event) => {
    event.preventDefault();
    const text = messageInput.value.trim();
    if (!text) return;
    messageInput.value = '';
    sendMessage(text);
  });

  if (sessionId) {
    sessionInput.value = sessionId;
    loadSession();
  } else {
    sessionInput.focus();
  }
})();
