import parser from '@babel/eslint-parser'
import hooks from 'eslint-plugin-react-hooks'

export default [{
  files: ['**/*.{ts,tsx}'],
  languageOptions: { parser, parserOptions: {
    requireConfigFile: false,
    babelOptions: { plugins: ['@babel/plugin-syntax-typescript'], parserOpts: { plugins: ['jsx'] } },
  } },
  plugins: { 'react-hooks': hooks },
  rules: {
    'react-hooks/rules-of-hooks': 'error', 'react-hooks/exhaustive-deps': 'error',
    'no-debugger': 'error', 'no-duplicate-imports': 'error', 'no-unreachable': 'error',
    'no-constant-condition': 'error', 'no-fallthrough': 'error', 'no-var': 'error',
    'prefer-const': 'error', eqeqeq: 'error',
  },
}]
