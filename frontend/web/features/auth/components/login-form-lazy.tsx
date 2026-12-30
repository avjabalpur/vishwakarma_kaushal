"use client";

import dynamic from "next/dynamic";

/**
 * The sign-in form as its own download. Every page uses something from this feature (the user menu), and would
 * otherwise also load the form with its validation library. Still rendered on the server.
 */
export const LoginForm = dynamic(() => import("./login-form").then((module) => module.LoginForm));
