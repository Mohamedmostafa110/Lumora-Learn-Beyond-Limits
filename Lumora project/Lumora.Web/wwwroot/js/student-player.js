
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        const videoElement = document.getElementById('lumoraVideoPlayer');

        if (!videoElement) return;

        let player = null;

        // Initialize Video.js
        if (typeof videojs !== 'undefined') {
            player = videojs(videoElement, {
                controls: true,
                autoplay: false,
                preload: 'metadata',
                fluid: false,
                fill: true,
                responsive: true,
                playbackRates: [0.75, 1, 1.25, 1.5, 2],
                controlBar: {
                    playbackRateMenuButton: true
                }
            });

            player.on('timeupdate', function () {
                const duration = player.duration();

                if (!duration || !Number.isFinite(duration)) return;

                const percent = Math.min(
                    100,
                    Math.floor((player.currentTime() / duration) * 100)
                );

                const progressBar =
                    document.getElementById('lessonLiveProgressBar');

                if (progressBar) {
                    progressBar.style.width = percent + '%';
                }
            });
        }

        // Get current video position
        function getCurrentTime() {
            return player
                ? player.currentTime()
                : videoElement.currentTime;
        }

        // Jump to bookmark position
        function setCurrentTime(position) {
            if (!Number.isFinite(position) || position < 0) return;

            if (player) {
                player.currentTime(position);
                player.play().catch(function () { });
            } else {
                videoElement.currentTime = position;
                videoElement.play().catch(function () { });
            }
        }

        // Save bookmark position through the existing MVC form
        const bookmarkForm = document.getElementById('bookmarkForm');
        const bookmarkPosition =
            document.getElementById('bookmarkPosition');

        if (bookmarkForm && bookmarkPosition) {
            bookmarkForm.addEventListener('submit', function () {
                bookmarkPosition.value =
                    Math.floor(getCurrentTime()).toString();
            });
        }

        // Jump to saved bookmarks
        document.querySelectorAll('.jump-bookmark').forEach(function (button) {
            button.addEventListener('click', function () {
                const position = Number(
                    button.getAttribute('data-position')
                );

                if (Number.isFinite(position) && position >= 0) {
                    setCurrentTime(position);
                }
            });
        });
    });
})();
