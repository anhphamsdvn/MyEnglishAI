// Reads English text aloud with the browser's own American English voice.
function speakEnglish(text, rate) {
    if (!window.speechSynthesis) return;
    const utterance = new SpeechSynthesisUtterance(text);
    utterance.lang = "en-US";
    utterance.rate = rate;
    const voices = speechSynthesis.getVoices().filter(v => v.lang.replace("_", "-") === "en-US");
    const voice = voices.find(v => /natural|google/i.test(v.name)) ?? voices[0];
    if (voice) utterance.voice = voice;
    speechSynthesis.cancel();
    speechSynthesis.speak(utterance);
}

document.addEventListener("click", event => {
    const button = event.target.closest("[data-speak]");
    if (!button) return;
    event.preventDefault(); // a button inside <summary> must not open or close the row
    speakEnglish(button.dataset.speak, Number(button.dataset.rate ?? 0.95));
});

document.addEventListener("submit", event => {
    const form = event.target;
    if (form.dataset.confirm && !confirm(form.dataset.confirm)) {
        event.preventDefault();
        return;
    }
    if (form.dataset.busy) {
        const button = form.querySelector("button");
        button.disabled = true;
        button.textContent = form.dataset.busy;
    }
});

const chat = document.querySelector(".chat");
if (chat) chat.scrollTop = chat.scrollHeight;
