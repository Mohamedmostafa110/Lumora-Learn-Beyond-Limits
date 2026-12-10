/**
 * ============================================================================
 * LUMORA — Unified AI Chat Widget Controller
 * Powers both:
 *  1) Student Lesson AI Assistant (Offcanvas Drawer in CoursePlayer)
 *  2) Public Customer Service Chatbot (Floating Widget in _Layout)
 * ============================================================================
 */
(function () {
  "use strict";

  const MAX_LENGTH = 500;

  function escapeHtml(str) {
    return str
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function formatInlineMarkdown(escapedLine) {
    // Allow ONLY safe internal relative links like [Course Title](/Catalog/Details/123)
    // Reject protocol-relative URLs (//...) or external schemes
    let html = escapedLine.replace(
      /\[([^\]]+)\]\((\/(?!\/)[A-Za-z0-9\-._~:/?#[\]@!$&'()*+,;=%]+)\)/g,
      '<a href="$2" class="lumora-ai-link">$1</a>'
    );

    // Inline code
    html = html.replace(/`([^`]+)`/g, "<code>$1</code>");

    // Bold (**text**)
    html = html.replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>");

    // Italic (*text*)
    html = html.replace(/(^|[^*])\*([^*\n]+)\*(?!\*)/g, "$1<em>$2</em>");

    return html;
  }

  function renderSafeMarkdown(rawText) {
    if (!rawText) return "";

    const normalized = rawText.replace(/\r\n/g, "\n").trim();
    const lines = normalized.split("\n");
    const output = [];
    let listType = null; // "ul" or "ol"

    const closeList = () => {
      if (listType) {
        output.push(`</${listType}>`);
        listType = null;
      }
    };

    let i = 0;
    while (i < lines.length) {
      const line = lines[i].trim();

      if (!line) {
        closeList();
        i++;
        continue;
      }

      // Horizontal rule (--- or ***)
      if (/^([-*_])\1{2,}$/.test(line)) {
        closeList();
        output.push("<hr />");
        i++;
        continue;
      }

      // Markdown Table (| col | col | followed by |---|---|)
      if (
        line.startsWith("|") &&
        i + 1 < lines.length &&
        /^\|?[\s:-]+\|[\s|:-]+$/.test(lines[i + 1].trim())
      ) {
        closeList();
        const parseRow = (rowStr) =>
          rowStr
            .trim()
            .replace(/^\|/, "")
            .replace(/\|$/, "")
            .split("|")
            .map((cell) => formatInlineMarkdown(escapeHtml(cell.trim())));

        const headers = parseRow(line);
        i += 2; // skip header and separator
        const rows = [];
        while (i < lines.length && lines[i].trim().startsWith("|")) {
          rows.push(parseRow(lines[i]));
          i++;
        }

        let tableHtml = '<div class="lumora-ai-table-wrap"><table><thead><tr>';
        for (const h of headers) tableHtml += `<th>${h}</th>`;
        tableHtml += "</tr></thead><tbody>";
        for (const r of rows) {
          tableHtml += "<tr>";
          for (const c of r) tableHtml += `<td>${c}</td>`;
          tableHtml += "</tr>";
        }
        tableHtml += "</tbody></table></div>";
        output.push(tableHtml);
        continue;
      }

      // Blockquote (> text)
      const quoteMatch = line.match(/^>\s?(.*)$/);
      if (quoteMatch) {
        closeList();
        output.push(`<blockquote>${formatInlineMarkdown(escapeHtml(quoteMatch[1]))}</blockquote>`);
        i++;
        continue;
      }

      // Headings (## or ###)
      const headingMatch = line.match(/^#{2,4}\s+(.+)$/);
      if (headingMatch) {
        closeList();
        output.push(`<h5>${formatInlineMarkdown(escapeHtml(headingMatch[1]))}</h5>`);
        i++;
        continue;
      }

      // Unordered list item (- or *)
      const ulMatch = line.match(/^[-*•]\s+(.+)$/);
      if (ulMatch) {
        if (listType !== "ul") {
          closeList();
          output.push("<ul>");
          listType = "ul";
        }
        output.push(`<li>${formatInlineMarkdown(escapeHtml(ulMatch[1]))}</li>`);
        i++;
        continue;
      }

      // Ordered list item (1. or 1))
      const olMatch = line.match(/^\d+[.)]\s+(.+)$/);
      if (olMatch) {
        if (listType !== "ol") {
          closeList();
          output.push("<ol>");
          listType = "ol";
        }
        output.push(`<li>${formatInlineMarkdown(escapeHtml(olMatch[1]))}</li>`);
        i++;
        continue;
      }

      closeList();
      output.push(`<p>${formatInlineMarkdown(escapeHtml(line))}</p>`);
      i++;
    }

    closeList();
    return output.join("");
  }

  function extractErrorMessage(data, statusCode) {
    if (data) {
      if (typeof data.error === "string" && data.error.trim()) {
        return data.error.trim();
      }
      if (typeof data === "string" && data.trim()) {
        return data.trim();
      }
      if (data.errors && typeof data.errors === "object") {
        const firstKey = Object.keys(data.errors)[0];
        if (firstKey && Array.isArray(data.errors[firstKey]) && data.errors[firstKey].length > 0) {
          return data.errors[firstKey][0];
        }
      }
      if (typeof data.title === "string" && data.title.trim()) {
        return data.title.trim();
      }
    }

    if (statusCode === 401) {
      return "Please sign in to use this assistant.";
    }
    if (statusCode === 403) {
      return "You do not have permission to access this lesson assistant.";
    }
    if (statusCode === 429) {
      return "You're sending messages too fast. Please wait a minute and try again.";
    }

    return "Something went wrong. Please try again in a moment.";
  }

  function initChatWidget(widgetEl) {
    if (!widgetEl || widgetEl.dataset.aiInitialized === "true") return;
    widgetEl.dataset.aiInitialized = "true";

    const endpoint = widgetEl.dataset.endpoint;
    const lessonId = widgetEl.dataset.lessonId || "";
    const welcomeText = widgetEl.dataset.welcome || "Hello! How can I help you today?";

    const messagesEl = widgetEl.querySelector("[data-ai-messages]");
    const formEl = widgetEl.querySelector("[data-ai-form]");
    const inputEl = widgetEl.querySelector("[data-ai-input]");
    const sendBtn = widgetEl.querySelector("[data-ai-send]");
    const charCountEl = widgetEl.querySelector("[data-ai-count]");
    const clearBtn = widgetEl.querySelector("[data-ai-clear]");
    const promptButtons = Array.from(widgetEl.querySelectorAll("[data-ai-prompt]"));

    if (!endpoint || !messagesEl || !formEl || !inputEl || !sendBtn) return;

    let isBusy = false;

    function scrollToBottom() {
      messagesEl.scrollTop = messagesEl.scrollHeight;
    }

    function appendMessage(role, content, isMarkdown) {
      const row = document.createElement("div");
      row.className = `lumora-ai-msg-row is-${role}`;

      if (role === "assistant" || role === "error") {
        const badge = document.createElement("div");
        badge.className = "lumora-ai-msg-badge";
        badge.innerHTML = role === "error"
          ? '<i class="bi bi-exclamation-triangle"></i>'
          : '<i class="bi bi-stars"></i>';
        row.appendChild(badge);
      }

      const bubble = document.createElement("div");
      bubble.className = "lumora-ai-bubble";
      bubble.setAttribute("dir", "auto");

      if (isMarkdown) {
        bubble.innerHTML = renderSafeMarkdown(content);
      } else {
        bubble.textContent = content;
      }

      row.appendChild(bubble);
      messagesEl.appendChild(row);
      scrollToBottom();
      return row;
    }

    function appendTypingIndicator() {
      const row = document.createElement("div");
      row.className = "lumora-ai-msg-row is-assistant";
      row.innerHTML = `
        <div class="lumora-ai-msg-badge"><i class="bi bi-stars"></i></div>
        <div class="lumora-ai-bubble">
          <div class="lumora-ai-typing" aria-label="Lumora AI is typing">
            <span></span><span></span><span></span>
          </div>
        </div>
      `;
      messagesEl.appendChild(row);
      scrollToBottom();
      return row;
    }

    function setBusy(busy) {
      isBusy = busy;
      inputEl.disabled = busy;
      sendBtn.disabled = busy;
      promptButtons.forEach((btn) => {
        btn.disabled = busy;
      });
    }

    function updateCharCount() {
      const len = inputEl.value.length;
      if (charCountEl) {
        charCountEl.textContent = `${len}/${MAX_LENGTH}`;
      }
      inputEl.style.height = "auto";
      inputEl.style.height = Math.min(inputEl.scrollHeight, 96) + "px";
    }

    function resetChat() {
      messagesEl.innerHTML = "";
      appendMessage("assistant", welcomeText, true);
    }

    async function sendQuestion(rawQuestion) {
      const question = (rawQuestion || "").trim();
      if (!question || isBusy) return;

      if (question.length > MAX_LENGTH) {
        appendMessage("error", `Please keep your question under ${MAX_LENGTH} characters.`, false);
        return;
      }

      appendMessage("user", question, false);
      inputEl.value = "";
      updateCharCount();

      setBusy(true);
      const typingRow = appendTypingIndicator();

      const payload = lessonId
        ? { lessonId: lessonId, question: question }
        : { question: question };

      try {
        const response = await fetch(endpoint, {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            "Accept": "application/json"
          },
          credentials: "same-origin",
          body: JSON.stringify(payload)
        });

        let data = null;
        const contentType = response.headers.get("content-type") || "";
        if (contentType.includes("application/json")) {
          data = await response.json();
        } else {
          const text = await response.text();
          data = text ? { error: text } : null;
        }

        typingRow.remove();

        if (!response.ok) {
          appendMessage("error", extractErrorMessage(data, response.status), false);
        } else if (data && typeof data.answer === "string" && data.answer.trim()) {
          appendMessage("assistant", data.answer, true);
        } else {
          appendMessage("error", "Sorry, I received an empty response. Please try again.", false);
        }
      } catch (err) {
        typingRow.remove();
        appendMessage("error", "Unable to reach Lumora AI right now. Please check your connection and try again.", false);
      } finally {
        setBusy(false);
        inputEl.focus();
      }
    }

    // Initial welcome message
    resetChat();
    updateCharCount();

    formEl.addEventListener("submit", function (e) {
      e.preventDefault();
      sendQuestion(inputEl.value);
    });

    inputEl.addEventListener("input", updateCharCount);

    inputEl.addEventListener("keydown", function (e) {
      if (e.key === "Enter" && !e.shiftKey) {
        e.preventDefault();
        sendQuestion(inputEl.value);
      }
    });

    promptButtons.forEach((btn) => {
      btn.addEventListener("click", function () {
        const prompt = btn.getAttribute("data-ai-prompt");
        if (prompt) {
          sendQuestion(prompt);
        }
      });
    });

    if (clearBtn) {
      clearBtn.addEventListener("click", function () {
        if (!isBusy) {
          resetChat();
          inputEl.focus();
        }
      });
    }

    // Focus input when Bootstrap Offcanvas opens (for Lesson AI Drawer)
    if (widgetEl.classList.contains("offcanvas")) {
      widgetEl.addEventListener("shown.bs.offcanvas", function () {
        inputEl.focus();
      });
    }
  }

  function initFloatingSupportToggle() {
    const fab = document.getElementById("lumoraSupportFab");
    const panel = document.getElementById("lumoraSupportPanel");
    const closeBtn = document.getElementById("lumoraSupportClose");
    if (!fab || !panel) return;

    function setOpen(open) {
      panel.classList.toggle("is-open", open);
      fab.setAttribute("aria-expanded", open ? "true" : "false");
      panel.setAttribute("aria-hidden", open ? "false" : "true");

      if (open) {
        const input = panel.querySelector("[data-ai-input]");
        if (input) {
          setTimeout(() => input.focus(), 180);
        }
      }
    }

    fab.addEventListener("click", function () {
      setOpen(!panel.classList.contains("is-open"));
    });

    if (closeBtn) {
      closeBtn.addEventListener("click", function () {
        setOpen(false);
      });
    }

    document.addEventListener("keydown", function (e) {
      if (e.key === "Escape" && panel.classList.contains("is-open")) {
        setOpen(false);
      }
    });
  }

  document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("[data-lumora-ai-widget]").forEach(initChatWidget);
    initFloatingSupportToggle();
  });
})();
