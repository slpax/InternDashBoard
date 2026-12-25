import React from "react";
import ReactDOM from "react-dom/client";
import "@dawod/thmanyah-font-web/sans.css";
import "@dawod/thmanyah-font-web/serif-display.css";
import App from "./App";
import "./index.css";

// نقطة تشغيل تطبيق React وربطه بالعنصر الموجود في index.html.
ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <App />
  </React.StrictMode>,
);
