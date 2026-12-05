
document.addEventListener("DOMContentLoaded", function () {
    const quizForm = document.getElementById("quizForm");

    if (!quizForm) return;

    quizForm.addEventListener("submit", function () {
        document.querySelectorAll(".multiple-choice").forEach(group => {
            const questionId = group.dataset.question;

            const selectedAnswers = Array.from(
                group.querySelectorAll(".multi-option:checked")
            ).map(option => option.value);

            const hiddenInput = quizForm.querySelector(
                `input.multi-answer[name="Answers[${questionId}]"]`
            );

            if (hiddenInput) {
                hiddenInput.value = selectedAnswers.join(",");
            }
        });
    });
});
