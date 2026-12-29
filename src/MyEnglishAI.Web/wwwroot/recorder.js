// Records the learner's voice for playback. The recording never leaves the browser.
function createRecorder(root, setStatus, onStart) {
    const button = root.querySelector("[data-record]");
    const audio = root.querySelector("audio");
    let recorder = null;
    let session = 0; // changing it discards a recording that is starting or running

    function clear() {
        audio.pause();
        audio.hidden = true;
        if (audio.src) URL.revokeObjectURL(audio.src);
        audio.removeAttribute("src");
    }

    function stop() {
        if (recorder?.state === "recording") recorder.stop();
    }

    async function start() {
        onStart();
        clear();
        setStatus("Đang xin quyền dùng micro...");
        button.disabled = true;
        const mine = ++session;
        try {
            const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
            const release = () => stream.getTracks().forEach(track => track.stop());
            if (mine !== session) return release();
            const chunks = [];
            const current = recorder = new MediaRecorder(stream);
            current.ondataavailable = event => chunks.push(event.data);
            current.onstop = () => {
                release();
                recorder = null;
                button.textContent = "Ghi âm giọng tôi";
                if (mine !== session) return;
                audio.src = URL.createObjectURL(new Blob(chunks, { type: current.mimeType }));
                audio.hidden = false;
                setStatus("Nghe lại và so sánh với giọng mẫu.");
            };
            current.start();
            button.textContent = "Dừng ghi âm";
            setStatus("Đang ghi âm, hãy đọc thật to!");
        } catch {
            setStatus("Không dùng được micro. Hãy cho phép micro trong trình duyệt rồi thử lại.");
        } finally {
            button.disabled = false;
        }
    }

    button.addEventListener("click", () => recorder ? stop() : start());
    return {
        // Ends the recording, keeps it, and silences playback.
        finish() { stop(); audio.pause(); },
        discard() { session++; stop(); clear(); },
    };
}
