window.advancedAccountingPrint = {
    printHtml: function (html) {
        return new Promise(function (resolve, reject) {
            let frame = null;
            let resolved = false;

            const cleanup = function () {
                if (frame && frame.parentNode) {
                    frame.parentNode.removeChild(frame);
                }
            };

            try {
                frame = document.createElement("iframe");
                frame.setAttribute("aria-hidden", "true");
                frame.style.position = "fixed";
                frame.style.left = "-10000px";
                frame.style.top = "0";
                frame.style.width = "900px";
                frame.style.height = "1200px";
                frame.style.border = "0";
                frame.style.opacity = "0";
                document.body.appendChild(frame);

                const frameWindow = frame.contentWindow;
                const frameDocument = frame.contentDocument;

                if (!frameWindow || !frameDocument) {
                    cleanup();
                    reject(new Error(
                        "The print frame could not be initialized."));
                    return;
                }

                const finish = function () {
                    if (!resolved) {
                        resolved = true;
                        resolve();
                    }

                    window.setTimeout(cleanup, 750);
                };

                frameWindow.addEventListener(
                    "afterprint",
                    finish,
                    { once: true });
                frameDocument.open();
                frameDocument.write(html);
                frameDocument.close();

                const openPrintDialog = function () {
                    try {
                        frameWindow.focus();
                        frameWindow.print();
                        window.setTimeout(finish, 1500);
                    } catch (error) {
                        cleanup();
                        reject(error);
                    }
                };

                if (frameDocument.fonts &&
                    frameDocument.fonts.ready) {
                    frameDocument.fonts.ready.then(
                        openPrintDialog,
                        openPrintDialog);
                } else {
                    window.setTimeout(openPrintDialog, 100);
                }
            } catch (error) {
                cleanup();
                reject(error);
            }
        });
    }
};
